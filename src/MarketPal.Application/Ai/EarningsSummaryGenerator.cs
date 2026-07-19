using System.Text.Json;
using MarketPal.Application.Ai.Dtos;
using MarketPal.Application.Common;
using MarketPal.Application.Common.Interfaces;
using MarketPal.Domain.Financials;

namespace MarketPal.Application.Ai;

public class EarningsSummaryGenerator(
    IStockNewsRepository stockNewsRepository,
    IPressReleaseRepository pressReleaseRepository,
    IFmpClient fmpClient,
    IAnthropicClient anthropicClient)
    : IEarningsSummaryGenerator
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<EarningsSummaryContentDto> GenerateAsync(EarningsCalendar earnings, CancellationToken ct = default)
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
