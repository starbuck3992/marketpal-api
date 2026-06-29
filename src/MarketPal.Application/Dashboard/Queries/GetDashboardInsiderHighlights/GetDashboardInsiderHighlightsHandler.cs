using MarketPal.Application.Common;
using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Dashboard.Dtos;
using MarketPal.Application.Financials.Helpers;
using MediatR;

namespace MarketPal.Application.Dashboard.Queries.GetDashboardInsiderHighlights;

public class GetDashboardInsiderHighlightsHandler(
    IDashboardSourceResolver sourceResolver,
    IInsiderTradeRepository insiderTradeRepository,
    IAiSummaryRepository aiSummaryRepository,
    IDashboardReadRepository dashboardReadRepository)
    : IRequestHandler<GetDashboardInsiderHighlightsQuery, GetDashboardInsiderHighlightsResult>
{
    private const int MaxLimit = 50;       // defensive cap so a caller can't request an unbounded list
    private const int LookbackDays = 90;   // "recent" window for what counts as a current highlight (tunable)

    public async Task<GetDashboardInsiderHighlightsResult> Handle(
        GetDashboardInsiderHighlightsQuery request, CancellationToken ct)
    {
        var source = await sourceResolver.ResolveAsync(request.UserId, request.WatchlistId, ct);
        if (!source.Found)
            return new GetDashboardInsiderHighlightsResult(SourceFound: false, []);

        if (source.StockIds.Count == 0)
            return new GetDashboardInsiderHighlightsResult(true, []);

        var limit = Math.Clamp(request.Limit, 1, MaxLimit);
        var filedSince = DateTime.UtcNow.AddDays(-LookbackDays);

        // Most significant N open-market (P/S) conviction trades by value across the source, recent
        // filings only — Take in SQL. Routine comp (RSU vesting, option exercises, awards) is excluded
        // so the strip never surfaces $0-value rows. A portfolio with no recent open-market activity
        // simply returns an empty strip, which is the honest signal.
        var top = await insiderTradeRepository.GetTopOpenMarketByValueByStockIdsAsync(source.StockIds, filedSince, limit, ct);
        if (top.Count == 0)
            return new GetDashboardInsiderHighlightsResult(true, []);

        var targetKeys = top.Select(t => TargetKey(t.StockId, t.TransactionDate)).ToList();
        var available = await aiSummaryRepository.GetExistingTargetKeysAsync(AiSummaryTypes.Insider, targetKeys, ct);
        var read = await dashboardReadRepository.GetReadItemIdsAsync(
            request.UserId, DashboardItemTypes.Insider, top.Select(t => t.Id), ct);

        var items = top.Select(t => new DashboardInsiderItemDto(
            Id: t.Id,
            StockId: t.StockId,
            Ticker: t.Stock.Ticker,
            TransactionDate: t.TransactionDate,
            ReportingName: t.ReportingName,
            TransactionCategory: InsiderTradeClassifier.GetCategory(t.TransactionType),
            SentimentDirection: InsiderTradeClassifier.GetSentiment(t.TransactionType),
            TransactionValue: InsiderTradeClassifier.GetTransactionValue(t.SecuritiesTransacted, t.Price),
            AiSummaryAvailable: available.Contains(TargetKey(t.StockId, t.TransactionDate)),
            IsRead: read.Contains(t.Id))).ToList();

        return new GetDashboardInsiderHighlightsResult(true, items);
    }

    private static string TargetKey(Guid stockId, DateTime transactionDate) => $"{stockId}:{transactionDate:yyyy-MM-dd}";
}
