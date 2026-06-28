using System.Text.Json;
using MarketPal.Application.Ai.Dtos;
using MarketPal.Application.Common;
using MarketPal.Application.Common.Interfaces;
using MarketPal.Domain.Ai;
using MarketPal.Domain.Auth;
using MarketPal.Domain.Financials;
using MediatR;

namespace MarketPal.Application.Ai.Commands.GetOrGenerateEarningsSummary;

public class GetOrGenerateEarningsSummaryHandler(
    IEarningsCalendarRepository earningsCalendarRepository,
    IAiSummaryRepository aiSummaryRepository,
    IUserRepository userRepository,
    ISummaryLocalizer localizer,
    IStockNewsRepository stockNewsRepository,
    IPressReleaseRepository pressReleaseRepository,
    IFmpClient fmpClient,
    IAnthropicClient anthropicClient)
    : IRequestHandler<GetOrGenerateEarningsSummaryCommand, GetOrGenerateEarningsSummaryResult>
{
    private const int Cost = TokenCosts.EarningsSummary;
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<GetOrGenerateEarningsSummaryResult> Handle(
        GetOrGenerateEarningsSummaryCommand request, CancellationToken ct)
    {
        // 1. The earnings event must exist. (The id is the API handle; the cache is keyed on the
        //    event's stable natural key (stockId, date), which survives import re-keying.)
        var earnings = await earningsCalendarRepository.GetByIdWithStockAsync(request.EarningsId, ct);
        if (earnings is null)
            return new GetOrGenerateEarningsSummaryResult(GetOrGenerateEarningsSummaryOutcome.NotFound);

        var language = await userRepository.GetLanguageAsync(request.UserId, ct) ?? UserLanguages.Default;

        var targetKey = TargetKey(earnings.StockId, earnings.Date);
        var existing = await aiSummaryRepository.FindAsync(AiSummaryTypes.Earnings, targetKey, ct);

        // 2. Already unlocked by this user → free.
        if (existing is not null && await aiSummaryRepository.IsUnlockedAsync(request.UserId, existing.Id, ct))
            return new GetOrGenerateEarningsSummaryResult(
                GetOrGenerateEarningsSummaryOutcome.AlreadyUnlocked,
                await localizer.LocalizeAsync<EarningsSummaryContentDto>(existing, language, ct));

        // 3. Charge the piece price (covers both unlock-cached and generate-new).
        if (!await userRepository.TryDebitTokensAsync(request.UserId, Cost, ct))
        {
            var user = await userRepository.GetByIdAsync(request.UserId, ct);
            return new GetOrGenerateEarningsSummaryResult(
                GetOrGenerateEarningsSummaryOutcome.InsufficientTokens,
                CurrentBalance: user?.TokenBalance ?? 0,
                RequiredAmount: Cost);
        }

        try
        {
            var now = DateTime.UtcNow;

            // 3a. Cache hit, not yet unlocked for this user → just record the unlock (no AI cost to us).
            if (existing is not null)
            {
                aiSummaryRepository.AddUnlock(new AiSummaryUnlock
                {
                    Id = Guid.NewGuid(),
                    UserId = request.UserId,
                    AiSummaryId = existing.Id,
                    CreatedAt = now,
                    UpdatedAt = now
                });
                await aiSummaryRepository.SaveChangesAsync(ct);

                return new GetOrGenerateEarningsSummaryResult(
                    GetOrGenerateEarningsSummaryOutcome.Unlocked,
                    await localizer.LocalizeAsync<EarningsSummaryContentDto>(existing, language, ct));
            }

            // 3b. Cache miss → gather context, call Claude, persist the shared summary + this user's unlock.
            var content = await GenerateAsync(earnings, ct);

            var summary = new AiSummary
            {
                Id = Guid.NewGuid(),
                SummaryType = AiSummaryTypes.Earnings,
                TargetKey = targetKey,
                Content = JsonSerializer.Serialize(content, JsonOptions),
                CreatedAt = now,
                UpdatedAt = now
            };
            aiSummaryRepository.AddSummary(summary);
            aiSummaryRepository.AddUnlock(new AiSummaryUnlock
            {
                Id = Guid.NewGuid(),
                UserId = request.UserId,
                AiSummaryId = summary.Id,
                CreatedAt = now,
                UpdatedAt = now
            });
            await aiSummaryRepository.SaveChangesAsync(ct);

            return new GetOrGenerateEarningsSummaryResult(
                GetOrGenerateEarningsSummaryOutcome.Generated,
                await localizer.LocalizeAsync<EarningsSummaryContentDto>(summary, language, ct));
        }
        catch
        {
            // Refund on any failure after the debit. CancellationToken.None so the refund lands
            // even if the caller cancelled. (A rare concurrent first-generation can hit the unique
            // (SummaryType, TargetKey) constraint here → that user is refunded and can retry, which
            // then takes the cache-hit path.)
            await userRepository.AddTokensAsync(request.UserId, Cost, CancellationToken.None);
            throw;
        }
    }

    private static string TargetKey(Guid stockId, DateOnly date) => $"{stockId}:{date:yyyy-MM-dd}";

    // ── AI generation ────────────────────────────────────────────────────

    private async Task<EarningsSummaryContentDto> GenerateAsync(EarningsCalendar earnings, CancellationToken ct)
    {
        var ticker = earnings.Stock.Ticker;
        var fromDate = earnings.Date.AddDays(-3);
        var toDate = earnings.Date.AddDays(3);
        var fromUtc = fromDate.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var toUtc = toDate.ToDateTime(TimeOnly.MaxValue, DateTimeKind.Utc);

        var news = await stockNewsRepository.GetByStockIdAsync(earnings.StockId, fromUtc, toUtc, ct);
        var pressReleases = await pressReleaseRepository.GetByStockIdAsync(earnings.StockId, fromUtc, toUtc, ct);
        var priceReactionPct = await TryGetPriceReactionAsync(ticker, earnings.Date, ct);

        var userPayload = new
        {
            ticker,
            companyName = earnings.Stock.Name,
            earningsDate = earnings.Date.ToString("yyyy-MM-dd"),
            announcementTime = earnings.AnnouncementTime,
            eps = new
            {
                actual = earnings.EpsActual,
                estimated = earnings.EpsEstimated,
                surprisePct = EarningsSurpriseCalculator.SurprisePct(earnings.EpsActual, earnings.EpsEstimated)
            },
            revenue = new
            {
                actual = earnings.RevenueActual,
                estimated = earnings.RevenueEstimated,
                surprisePct = EarningsSurpriseCalculator.SurprisePct(earnings.RevenueActual, earnings.RevenueEstimated)
            },
            priceReactionPct,
            news = news.Select(n => new { n.PublishedDate, n.Site, n.Title }),
            pressReleases = pressReleases.Select(p => new { p.PublishedDate, p.Site, p.Title })
        };

        const string systemPrompt =
            "You are a financial analyst writing a concise earnings summary for retail investors. " +
            "You receive one company's earnings result (EPS and revenue actual vs estimate with surprise %), " +
            "the stock's price reaction, and news/press releases around the report date. Produce:\n" +
            "- summary: 3-5 sentences on what happened and how the market took it. Cite the numbers. No hype.\n" +
            "- highlights: the few most important facts (beats/misses, notable news, guidance if mentioned).\n" +
            "- pros: concrete positives from this report.\n" +
            "- cons: concrete negatives / risks from this report.\n" +
            "- outlook: \"Bullish\" | \"Bearish\" | \"Neutral\" based purely on this report's signals.\n" +
            "Be factual and specific. If data is thin, say so rather than inventing. Output via the submit_summary tool.";

        var inputSchema = new
        {
            type = "object",
            properties = new
            {
                summary = new { type = "string" },
                highlights = new { type = "array", items = new { type = "string" } },
                pros = new { type = "array", items = new { type = "string" } },
                cons = new { type = "array", items = new { type = "string" } },
                outlook = new { type = "string", @enum = new[] { "Bullish", "Bearish", "Neutral" } }
            },
            required = new[] { "summary", "highlights", "pros", "cons", "outlook" }
        };

        return await anthropicClient.GenerateStructuredAsync<EarningsSummaryContentDto>(
            systemPrompt: systemPrompt,
            userMessage: JsonSerializer.Serialize(userPayload, JsonOptions),
            toolName: "submit_summary",
            toolDescription: "Submit the structured earnings summary.",
            inputSchema: inputSchema,
            ct: ct);
    }

    /// <summary>Best-effort EOD price move from just before the report to a few days after.</summary>
    private async Task<decimal?> TryGetPriceReactionAsync(string ticker, DateOnly earningsDate, CancellationToken ct)
    {
        try
        {
            var prices = await fmpClient.GetHistoricalPriceEodAsync(
                ticker,
                earningsDate.AddDays(-3).ToString("yyyy-MM-dd"),
                earningsDate.AddDays(5).ToString("yyyy-MM-dd"),
                ct);

            var ordered = prices.OrderBy(p => p.Date).ToList();
            if (ordered.Count < 2 || ordered[0].Price <= 0) return null;

            return Math.Round((ordered[^1].Price - ordered[0].Price) / ordered[0].Price * 100m, 2);
        }
        catch
        {
            return null; // price reaction is a nice-to-have; never fail the summary over it
        }
    }
}
