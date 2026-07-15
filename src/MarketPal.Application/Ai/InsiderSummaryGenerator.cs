using System.Text.Json;
using MarketPal.Application.Ai.Dtos;
using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Financials.Helpers;
using MarketPal.Domain.Financials;

namespace MarketPal.Application.Ai;

public class InsiderSummaryGenerator(
    IInsiderTradeRepository insiderTradeRepository,
    IAnthropicClient anthropicClient)
    : IInsiderSummaryGenerator
{
    // The summary unit: the stock's insider activity in the 90 days up to (and including) the anchor
    // trade's transaction date. The window only ever looks backward, so it's closed and deterministic.
    private const int WindowDays = 90;

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<InsiderSummaryContentDto> GenerateAsync(
        InsiderTrade anchor, DateOnly anchorDate, CancellationToken ct = default)
    {
        // Window covers the full anchor day: [anchorDate-90d 00:00, anchorDate 23:59:59.9999999] UTC,
        // so every same-day trade is included and nothing in the future leaks in.
        var fromUtc = anchorDate.AddDays(-WindowDays).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var toUtc = anchorDate.ToDateTime(TimeOnly.MaxValue, DateTimeKind.Utc);

        var trades = await insiderTradeRepository.GetByStockIdAsync(anchor.StockId, fromUtc, toUtc, ct);

        var enriched = trades
            .Select(t => new
            {
                transactionDate = t.TransactionDate.ToString("yyyy-MM-dd"),
                insider = t.ReportingName,
                role = t.TypeOfOwner,
                category = InsiderTradeClassifier.GetCategory(t.TransactionType),
                sentiment = InsiderTradeClassifier.GetSentiment(t.TransactionType),
                acquisitionOrDisposition = t.AcquisitionOrDisposition,
                shares = t.SecuritiesTransacted,
                price = t.Price,
                value = InsiderTradeClassifier.GetTransactionValue(t.SecuritiesTransacted, t.Price),
                pctOfHoldings = InsiderTradeClassifier.GetPercentageOfHoldings(
                    t.SecuritiesTransacted, t.SecuritiesOwned, t.AcquisitionOrDisposition)
            })
            .OrderByDescending(t => t.value)
            .ToList();

        var buyValue = enriched
            .Where(t => t.sentiment == InsiderTradeClassifier.SentimentBullish)
            .Sum(t => t.value);
        var sellValue = enriched
            .Where(t => t.sentiment == InsiderTradeClassifier.SentimentBearish)
            .Sum(t => t.value);

        // The summary is keyed on (stock, transactionDate) and shared by every trade that day, so the
        // emphasis is all of the analyzed date's transactions taken together — with the rest of the
        // 90-day window kept only as context.
        var analyzedDate = anchorDate.ToString("yyyy-MM-dd");
        var transactionsOnAnalyzedDate = enriched.Where(t => t.transactionDate == analyzedDate).ToList();
        var priorActivity = enriched.Where(t => t.transactionDate != analyzedDate).ToList();

        var userPayload = new
        {
            ticker = anchor.Stock.Ticker,
            companyName = anchor.Stock.Name,
            analyzedDate,
            window = new
            {
                from = fromUtc.ToString("yyyy-MM-dd"),
                to = anchorDate.ToString("yyyy-MM-dd"),
                days = WindowDays
            },
            aggregates = new
            {
                tradeCount = enriched.Count,
                distinctInsiders = trades.Select(t => t.ReportingName).Distinct().Count(),
                openMarketBuyValue = buyValue,
                openMarketSellValue = sellValue,
                netOpenMarketValue = buyValue - sellValue
            },
            // The focus of the summary: what happened on the analyzed date.
            transactionsOnAnalyzedDate,
            // Prior ~90 days, for context only.
            priorActivity
        };

        const string systemPrompt =
            "You are a financial analyst writing a concise insider-activity summary for retail investors. " +
            "The summary covers one company's insider transactions on a specific analyzed date — all of that " +
            "day's transactions taken together, not any single one. You receive that date's transactions plus " +
            "the company's other insider activity over the prior ~90 days as context (open-market buys/sells, " +
            "option exercises, awards, gifts), each with the insider, role, value, and % of their holdings, " +
            "plus aggregate open-market buy/sell totals for the window. Keep the summary primarily about the " +
            "analyzed date's transactions; use the prior 90 days only to interpret them — are they part of a " +
            "cluster, a reversal of recent behavior, in line with or against the trend, unusually large? Produce:\n" +
            "- summary: 3-5 sentences. Lead with what the insiders did on the analyzed date and cite the numbers " +
            "(insiders, roles, values, % of holdings), then place it in the 90-day context (net open-market " +
            "buy/sell balance, clustering). No hype.\n" +
            "- highlights: the few most significant facts, leading with the analyzed date's transactions (who, what, how much).\n" +
            "- pros: concrete bullish signals, weighted toward the analyzed date's transactions and any supporting cluster.\n" +
            "- cons: concrete bearish signals / caveats (e.g. heavy selling, or activity that's just option " +
            "exercises and awards rather than conviction buys).\n" +
            "- sentiment: \"Bullish\" | \"Bearish\" | \"Neutral\" — primarily reflecting the analyzed date's " +
            "transactions, informed by the net open-market signal. Treat option exercises, awards, and gifts " +
            "as neutral, not conviction trades.\n" +
            "Be factual and specific. If the analyzed date's activity is thin, say so rather than inventing. " +
            "Output via the submit_summary tool.";

        var inputSchema = new
        {
            type = "object",
            properties = new
            {
                summary = new { type = "string" },
                highlights = new { type = "array", items = new { type = "string" } },
                pros = new { type = "array", items = new { type = "string" } },
                cons = new { type = "array", items = new { type = "string" } },
                sentiment = new { type = "string", @enum = new[] { "Bullish", "Bearish", "Neutral" } }
            },
            required = new[] { "summary", "highlights", "pros", "cons", "sentiment" }
        };

        return await anthropicClient.GenerateStructuredAsync<InsiderSummaryContentDto>(
            systemPrompt: systemPrompt,
            userMessage: JsonSerializer.Serialize(userPayload, JsonOptions),
            toolName: "submit_summary",
            toolDescription: "Submit the structured insider-activity summary.",
            inputSchema: inputSchema,
            ct: ct);
    }
}
