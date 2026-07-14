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
/// to MaxAttempts; otherwise Failed. Earnings fires are enriched (numbers + shared AI summary)
/// fail-soft — enrichment can never block delivery. No recipient address or message body is logged.
/// </summary>
public class DeliverAlertFiresHandler(
    IAlertFireRepository fireRepository,
    IUserRepository userRepository,
    IEmailSender emailSender,
    IDiscordNotifier discordNotifier,
    IEarningsCalendarRepository earningsCalendarRepository,
    IAiSummaryRepository aiSummaryRepository,
    IEarningsSummaryGenerator summaryGenerator,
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
            var enrichment = await TryEnrichEarningsAsync(fire, language, ct);
            var message = AlertMessageComposer.Compose(fire, language, enrichment);

            var anySent = false;
            var anyTransient = false;
            var errors = new List<string>();

            foreach (var channel in fire.DeliveryChannelsSnapshot.Split(
                         ',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                DeliveryAttempt attempt;
                if (string.Equals(channel, nameof(DeliveryChannel.Email), StringComparison.OrdinalIgnoreCase))
                {
                    if (string.IsNullOrEmpty(user.Email)) { errors.Add("Email: not linked"); continue; }
                    sendAttempts++;
                    attempt = await emailSender.SendAsync(
                        user.Email, message.EmailSubject, message.EmailHtml,
                        $"fire-{fire.Id}-a{fire.AttemptCount}", ct);
                }
                else if (string.Equals(channel, nameof(DeliveryChannel.Discord), StringComparison.OrdinalIgnoreCase))
                {
                    if (string.IsNullOrEmpty(user.DiscordId)) { errors.Add("Discord: not linked"); continue; }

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

    // ── earnings enrichment (fail-soft) ─────────────────────────────────────

    private async Task<EarningsEnrichment?> TryEnrichEarningsAsync(AlertFire fire, string language, CancellationToken ct)
    {
        if (fire.Alert.Type != AlertType.ReportEvent || fire.Alert.EventType != ReportEventType.Earnings)
            return null;

        try
        {
            if (!DateOnly.TryParseExact(fire.FiredForPeriod, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out var date))
                return null;

            var earnings = await earningsCalendarRepository.GetByStockAndDateAsync(fire.Alert.StockId, date, ct);
            if (earnings is null) return null;

            string? aiSummaryText = null;
            try
            {
                aiSummaryText = await GetOrGenerateSummaryTextAsync(earnings, language, ct);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // AI prose is a bonus — the numbers still go out.
                logger.LogWarning(ex, "Alert fire {FireId}: AI summary enrichment failed", fire.Id);
            }

            return new EarningsEnrichment(
                earnings.EpsActual, earnings.EpsEstimated,
                EarningsSurpriseCalculator.SurprisePct(earnings.EpsActual, earnings.EpsEstimated),
                earnings.RevenueActual, earnings.RevenueEstimated,
                EarningsSurpriseCalculator.SurprisePct(earnings.RevenueActual, earnings.RevenueEstimated),
                aiSummaryText);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "Alert fire {FireId}: earnings enrichment failed", fire.Id);
            return null;
        }
    }

    /// <summary>
    /// The shared get-or-generate: reuses a cached earnings summary or generates + persists one
    /// (system-paid — no token debit, no unlock; in-app viewing stays a paid unlock). Localized via
    /// the existing prose localizer. A concurrent-generation unique-index race falls back to the
    /// winner's row — safe to clear the tracker here because fires are loaded without tracking.
    /// </summary>
    private async Task<string?> GetOrGenerateSummaryTextAsync(
        Domain.Financials.EarningsCalendar earnings, string language, CancellationToken ct)
    {
        var targetKey = AiSummaryTypes.EarningsTargetKey(earnings.StockId, earnings.Date);
        var summary = await aiSummaryRepository.FindAsync(AiSummaryTypes.Earnings, targetKey, ct);

        if (summary is null)
        {
            var content = await summaryGenerator.GenerateAsync(earnings, ct);
            var now = DateTime.UtcNow;
            summary = new AiSummary
            {
                Id = Guid.NewGuid(),
                SummaryType = AiSummaryTypes.Earnings,
                TargetKey = targetKey,
                Content = JsonSerializer.Serialize(content, JsonOptions),
                CreatedAt = now,
                UpdatedAt = now
            };
            aiSummaryRepository.AddSummary(summary);
            try
            {
                await aiSummaryRepository.SaveChangesAsync(ct);
            }
            catch (Exception)
            {
                // Concurrent first-generation hit the unique (SummaryType, TargetKey) index — drop our
                // tracked insert and use the winner's row.
                aiSummaryRepository.ClearChangeTracker();
                summary = await aiSummaryRepository.FindAsync(AiSummaryTypes.Earnings, targetKey, ct);
                if (summary is null) throw;
            }
        }

        var localized = await localizer.LocalizeAsync<EarningsSummaryContentDto>(summary, language, ct);
        return localized.Summary;
    }

    private static string? Truncate(string? value) =>
        value is { Length: > MaxLastErrorLength } ? value[..MaxLastErrorLength] : value;
}
