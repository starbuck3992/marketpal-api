using System.Globalization;
using System.Text.Json;
using MarketPal.Application.Ai;
using MarketPal.Application.Ai.Dtos;
using MarketPal.Application.Common;
using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Common.Models;
using MarketPal.Domain.Ai;
using MarketPal.Domain.Alerts;
using MarketPal.Domain.Auth;
using MediatR;
using Microsoft.Extensions.Logging;

namespace MarketPal.Application.Alerts.Commands.DeliverAlertFires;

/// <summary>
/// Drains due Pending fires (oldest first, bounded batch): composes the localized message once per
/// fire, sends to each linked channel, then persists the outcome per fire (durable — a crash
/// mid-batch never loses completed work; the Resend idempotency key makes a replay of the same
/// attempt a no-op). Fires are loaded read-only; state goes back via a single UPDATE per fire.
/// Semantics: ≥1 channel delivered → Sent (partial noted in LastError; the failed channel is NOT
/// retried, as that would double-send the delivered one); all failures transient → backoff retry up
/// to MaxAttempts; otherwise Failed. Report-event fires are enriched fail-soft — earnings get the
/// reported numbers plus (if the alert's GenerateAiSummary toggle is on) a shared AI summary; insider
/// fires get a shared AI summary when the toggle is on. Enrichment can never block delivery. No
/// recipient address or message body is logged.
/// </summary>
public class DeliverAlertFiresHandler(
    IAlertFireRepository fireRepository,
    IUserRepository userRepository,
    IEmailSender emailSender,
    IDiscordNotifier discordNotifier,
    IEarningsCalendarRepository earningsCalendarRepository,
    IInsiderTradeRepository insiderTradeRepository,
    IAiSummaryRepository aiSummaryRepository,
    IEarningsSummaryGenerator earningsSummaryGenerator,
    IInsiderSummaryGenerator insiderSummaryGenerator,
    ISummaryLocalizer localizer,
    ILogger<DeliverAlertFiresHandler> logger)
    : IRequestHandler<DeliverAlertFiresCommand, DeliverAlertFiresResult>
{
    private const int MaxBatch = 200;
    private const int MaxAttempts = 5;
    private const int MaxLastErrorLength = 500;
    private static readonly TimeSpan BaseBackoff = TimeSpan.FromMinutes(5);
    // How long a claimed-but-unfinished fire stays leased before another run may retry it (covers the
    // per-fire work: AI enrichment with a 5-min model timeout + the sends).
    private static readonly TimeSpan ClaimLease = TimeSpan.FromMinutes(15);
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<DeliverAlertFiresResult> Handle(DeliverAlertFiresCommand request, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var fires = await fireRepository.GetDuePendingAsync(MaxBatch, now, ct);
        if (fires.Count == 0)
            return new DeliverAlertFiresResult(0, 0, 0);

        var recipients = (await userRepository.GetDeliveryRecipientsAsync(
                fires.Select(f => f.UserId).Distinct().ToList(), ct))
            .ToDictionary(r => r.Id);

        int sent = 0, retried = 0, failed = 0, sendAttempts = 0, sentChannels = 0;
        var discordRateLimited = false;

        foreach (var fire in fires)
        {
            ct.ThrowIfCancellationRequested();

            // Claim the fire so an overlapping execution cannot also send it. Losing the claim means
            // another run already owns this fire → skip it (no double-send).
            if (!await fireRepository.TryClaimForDeliveryAsync(
                    fire.Id, fire.AttemptCount, now, DateTime.UtcNow + ClaimLease, ct))
                continue;

            if (!recipients.TryGetValue(fire.UserId, out var user))
            {
                await fireRepository.ApplyDeliveryStateAsync(
                    fire.Id, AlertFireStatus.Failed, fire.AttemptCount + 1, null, "user not found", ct);
                failed++;
                continue;
            }

            var language = string.IsNullOrEmpty(user.Language) ? UserLanguages.Default : user.Language;
            var (enrichment, aiSummaryText) = await BuildEnrichmentAsync(fire, language, ct);
            var message = AlertMessageComposer.Compose(fire, language, enrichment, aiSummaryText);

            var anySent = false;
            var anyTransient = false;
            var errors = new List<string>();

            foreach (var channel in fire.DeliveryChannelsSnapshot.Split(
                         ',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                DeliveryAttempt attempt;
                if (string.Equals(channel, nameof(DeliveryChannel.Email), StringComparison.OrdinalIgnoreCase))
                {
                    if (string.IsNullOrEmpty(user.Email)) { errors.Add("Email not connected"); continue; }
                    sendAttempts++;
                    attempt = await emailSender.SendAsync(
                        user.Email, message.EmailSubject, message.EmailHtml,
                        $"fire-{fire.Id}-a{fire.AttemptCount}", ct);
                }
                else if (string.Equals(channel, nameof(DeliveryChannel.Discord), StringComparison.OrdinalIgnoreCase))
                {
                    if (string.IsNullOrEmpty(user.DiscordId)) { errors.Add("Discord not connected"); continue; }

                    // A prior fire this run hit Discord's rate limit — stop hitting the exhausted route;
                    // defer the rest to the next execution instead of hammering it.
                    if (discordRateLimited)
                    {
                        anyTransient = true;
                        errors.Add("Discord: rate-limited (deferred to next run)");
                        continue;
                    }

                    sendAttempts++;
                    attempt = await discordNotifier.SendDirectMessageAsync(user.DiscordId, message.Discord, ct);
                    if (attempt.RateLimited) discordRateLimited = true;
                }
                else
                {
                    errors.Add($"{channel}: unknown channel");
                    continue;
                }

                switch (attempt.Result)
                {
                    case DeliverySendResult.Sent:
                        anySent = true;
                        sentChannels++;
                        break;
                    case DeliverySendResult.TransientFailure:
                        anyTransient = true;
                        errors.Add($"{channel}: {attempt.Error}");
                        break;
                    default:
                        errors.Add($"{channel}: {attempt.Error}");
                        break;
                }
            }

            var attempts = fire.AttemptCount + 1;
            var lastError = errors.Count > 0 ? Truncate(string.Join("; ", errors)) : null;

            if (anySent)
            {
                await fireRepository.ApplyDeliveryStateAsync(
                    fire.Id, AlertFireStatus.Sent, attempts, null, lastError, ct);
                sent++;
            }
            else if (anyTransient && attempts < MaxAttempts)
            {
                // Anchor to the write-time clock, not batch-start, so a long batch can't schedule the
                // retry in the past.
                var nextAttemptAt = DateTime.UtcNow + BaseBackoff * Math.Pow(2, attempts - 1); // 5, 10, 20, 40 min
                await fireRepository.ApplyDeliveryStateAsync(
                    fire.Id, AlertFireStatus.Pending, attempts, nextAttemptAt, lastError, ct);
                retried++;
            }
            else
            {
                await fireRepository.ApplyDeliveryStateAsync(
                    fire.Id, AlertFireStatus.Failed, attempts, null, lastError ?? "no deliverable channel", ct);
                failed++;
            }

            logger.LogInformation("Alert fire {FireId} delivery: sent={Sent} attempts={Attempts}",
                fire.Id, anySent, attempts);
        }

        // A whole-batch send failure (several real attempts, zero successes) is a systemic outage —
        // exit non-zero so Cloud Monitoring pages. Per-fire state is already persisted above.
        if (sendAttempts >= 5 && sentChannels == 0)
            throw new InvalidOperationException(
                $"DeliverAlertFires: all {sendAttempts} send attempts failed — likely a provider/config outage.");

        logger.LogInformation(
            "DeliverAlertFires: {Sent} sent, {Retried} scheduled for retry, {Failed} failed (batch of {Batch}).",
            sent, retried, failed, fires.Count);
        return new DeliverAlertFiresResult(sent, retried, failed);
    }

    // ── report-event enrichment (fail-soft) ─────────────────────────────────

    /// <summary>
    /// Builds a report-event fire's enrichment: earnings numbers (always, for earnings) + the AI-summary
    /// prose (earnings or insider), the latter only when the alert's GenerateAiSummary toggle is on.
    /// Fully fail-soft — any failure returns what it has so the base message still sends.
    /// </summary>
    private async Task<(EarningsEnrichment? Enrichment, string? AiSummaryText)> BuildEnrichmentAsync(
        AlertFire fire, string language, CancellationToken ct)
    {
        if (fire.Alert.Type != AlertType.ReportEvent)
            return (null, null);

        if (fire.Alert.EventType == ReportEventType.Earnings)
            return await BuildEarningsEnrichmentAsync(fire, language, ct);

        if (fire.Alert.EventType == ReportEventType.Insider && fire.Alert.GenerateAiSummary)
            return (null, await TryGetInsiderAiTextAsync(fire, language, ct));

        return (null, null);
    }

    private async Task<(EarningsEnrichment? Enrichment, string? AiSummaryText)> BuildEarningsEnrichmentAsync(
        AlertFire fire, string language, CancellationToken ct)
    {
        try
        {
            if (!DateOnly.TryParseExact(fire.FiredForPeriod, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out var date))
                return (null, null);

            var earnings = await earningsCalendarRepository.GetByStockAndDateAsync(fire.Alert.StockId, date, ct);
            if (earnings is null) return (null, null);

            // The numbers always ship; the AI prose only when the user left the toggle on.
            string? aiText = null;
            if (fire.Alert.GenerateAiSummary)
            {
                try
                {
                    aiText = await GetOrGenerateEarningsSummaryTextAsync(earnings, language, ct);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    logger.LogWarning(ex, "Alert fire {FireId}: earnings AI summary failed", fire.Id);
                }
            }

            var enrichment = new EarningsEnrichment(
                earnings.EpsActual, earnings.EpsEstimated,
                EarningsSurpriseCalculator.SurprisePct(earnings.EpsActual, earnings.EpsEstimated),
                earnings.RevenueActual, earnings.RevenueEstimated,
                EarningsSurpriseCalculator.SurprisePct(earnings.RevenueActual, earnings.RevenueEstimated));
            return (enrichment, aiText);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "Alert fire {FireId}: earnings enrichment failed", fire.Id);
            return (null, null);
        }
    }

    private async Task<string?> TryGetInsiderAiTextAsync(AlertFire fire, string language, CancellationToken ct)
    {
        try
        {
            // The insider fire's EventKey is "insider:{tradeId}" — the anchor trade's row id.
            const string prefix = "insider:";
            if (!fire.EventKey.StartsWith(prefix, StringComparison.Ordinal)
                || !Guid.TryParse(fire.EventKey[prefix.Length..], out var tradeId))
                return null;

            var anchor = await insiderTradeRepository.GetByIdWithStockAsync(tradeId, ct);
            if (anchor is null) return null;

            return await GetOrGenerateInsiderSummaryTextAsync(anchor, language, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "Alert fire {FireId}: insider AI summary failed", fire.Id);
            return null;
        }
    }

    /// <summary>
    /// System-paid (no token debit, no unlock) get-or-generate for the earnings summary — reuses a cached
    /// row or generates + persists one, localized. In-app viewing stays a paid unlock.
    /// </summary>
    private async Task<string?> GetOrGenerateEarningsSummaryTextAsync(
        Domain.Financials.EarningsCalendar earnings, string language, CancellationToken ct)
    {
        var targetKey = AiSummaryTypes.EarningsTargetKey(earnings.StockId, earnings.Date);
        var summary = await aiSummaryRepository.FindAsync(AiSummaryTypes.Earnings, targetKey, ct)
                      ?? await PersistSharedSummaryAsync(
                          AiSummaryTypes.Earnings, targetKey, await earningsSummaryGenerator.GenerateAsync(earnings, ct), ct);

        var localized = await localizer.LocalizeAsync<EarningsSummaryContentDto>(summary, language, ct);
        return localized.Summary;
    }

    /// <summary>System-paid get-or-generate for the insider summary, mirroring the earnings one.</summary>
    private async Task<string?> GetOrGenerateInsiderSummaryTextAsync(
        Domain.Financials.InsiderTrade anchor, string language, CancellationToken ct)
    {
        var anchorDate = DateOnly.FromDateTime(anchor.TransactionDate);
        var targetKey = AiSummaryTypes.InsiderTargetKey(anchor.StockId, anchorDate);
        var summary = await aiSummaryRepository.FindAsync(AiSummaryTypes.Insider, targetKey, ct)
                      ?? await PersistSharedSummaryAsync(
                          AiSummaryTypes.Insider, targetKey, await insiderSummaryGenerator.GenerateAsync(anchor, anchorDate, ct), ct);

        var localized = await localizer.LocalizeAsync<InsiderSummaryContentDto>(summary, language, ct);
        return localized.Summary;
    }

    /// <summary>
    /// Persists a shared (system-paid, no unlock) AiSummary. On a concurrent-first-generation unique-index
    /// race, drops the tracked insert and returns the winner's row (safe to clear the tracker — fires are
    /// loaded without tracking).
    /// </summary>
    private async Task<AiSummary> PersistSharedSummaryAsync<T>(
        string summaryType, string targetKey, T content, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var summary = new AiSummary
        {
            Id = Guid.NewGuid(),
            SummaryType = summaryType,
            TargetKey = targetKey,
            Content = JsonSerializer.Serialize(content, JsonOptions),
            CreatedAt = now,
            UpdatedAt = now
        };
        aiSummaryRepository.AddSummary(summary);
        try
        {
            await aiSummaryRepository.SaveChangesAsync(ct);
            return summary;
        }
        catch (Exception)
        {
            aiSummaryRepository.ClearChangeTracker();
            var winner = await aiSummaryRepository.FindAsync(summaryType, targetKey, ct);
            if (winner is null) throw;
            return winner;
        }
    }

    private static string? Truncate(string? value) =>
        value is { Length: > MaxLastErrorLength } ? value[..MaxLastErrorLength] : value;
}
