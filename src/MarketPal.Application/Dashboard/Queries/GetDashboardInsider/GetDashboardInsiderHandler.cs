using MarketPal.Application.Common;
using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Dashboard.Dtos;
using MarketPal.Application.Financials.Helpers;
using MediatR;

namespace MarketPal.Application.Dashboard.Queries.GetDashboardInsider;

public class GetDashboardInsiderHandler(
    IDashboardSourceResolver sourceResolver,
    IStockRepository stockRepository,
    IInsiderTradeRepository insiderTradeRepository,
    IAiSummaryRepository aiSummaryRepository,
    IDashboardReadRepository dashboardReadRepository)
    : IRequestHandler<GetDashboardInsiderQuery, GetDashboardInsiderResult>
{
    private static readonly DashboardInsiderPageDto Empty = new(0, []);

    public async Task<GetDashboardInsiderResult> Handle(GetDashboardInsiderQuery request, CancellationToken ct)
    {
        var source = await sourceResolver.ResolveAsync(request.UserId, request.WatchlistId, ct);
        if (!source.Found)
            return new GetDashboardInsiderResult(SourceFound: false, Empty);

        if (source.StockIds.Count == 0)
            return new GetDashboardInsiderResult(true, Empty);

        // Optional ticker filter — narrow to the intersection of the source and the requested tickers.
        var effectiveStockIds = await ApplyTickerFilter(source.StockIds, request.Tickers, ct);
        if (effectiveStockIds.Count == 0)
            return new GetDashboardInsiderResult(true, Empty);

        var skip = request.Page * request.Limit;

        var (trades, totalCount) = await insiderTradeRepository.GetByStockIdsPagedAsync(
            effectiveStockIds, skip, request.Limit, ct);
        if (trades.Count == 0)
            return new GetDashboardInsiderResult(true, new DashboardInsiderPageDto(totalCount, []));

        // AI-summary flags only for this page's trades. The summary is keyed on (stockId, transactionDate),
        // so multiple trades on the same day collapse to one key — duplicates here are harmless.
        var targetKeys = trades.Select(t => TargetKey(t.StockId, t.TransactionDate)).ToList();
        var available = await aiSummaryRepository.GetExistingTargetKeysAsync(AiSummaryTypes.Insider, targetKeys, ct);
        var unlocked = await aiSummaryRepository.GetUnlockedTargetKeysAsync(request.UserId, AiSummaryTypes.Insider, targetKeys, ct);

        // Per-user read state for this page's trades.
        var read = await dashboardReadRepository.GetReadItemIdsAsync(
            request.UserId, DashboardItemTypes.Insider, trades.Select(t => t.Id), ct);

        var items = trades.Select(t =>
        {
            var key = TargetKey(t.StockId, t.TransactionDate);
            return new DashboardInsiderDto(
                Id: t.Id,
                StockId: t.StockId,
                Ticker: t.Stock.Ticker,
                CompanyName: t.Stock.Name,
                FilingDate: t.FilingDate,
                TransactionDate: t.TransactionDate,
                ReportingName: t.ReportingName,
                TypeOfOwner: t.TypeOfOwner,
                TransactionType: t.TransactionType,
                TransactionCategory: InsiderTradeClassifier.GetCategory(t.TransactionType),
                SentimentDirection: InsiderTradeClassifier.GetSentiment(t.TransactionType),
                AcquisitionOrDisposition: t.AcquisitionOrDisposition,
                DirectOrIndirect: t.DirectOrIndirect,
                FormType: t.FormType,
                FormTypeBase: InsiderTradeClassifier.GetFormTypeBase(t.FormType),
                SecuritiesTransacted: t.SecuritiesTransacted,
                SecuritiesOwned: t.SecuritiesOwned,
                Price: t.Price,
                TransactionValue: InsiderTradeClassifier.GetTransactionValue(t.SecuritiesTransacted, t.Price),
                PercentageOfHoldings: InsiderTradeClassifier.GetPercentageOfHoldings(
                    t.SecuritiesTransacted, t.SecuritiesOwned, t.AcquisitionOrDisposition),
                SecurityName: t.SecurityName,
                Url: t.Url,
                AiSummaryAvailable: available.Contains(key),
                AiSummaryUnlocked: unlocked.Contains(key),
                IsRead: read.Contains(t.Id));
        }).ToList();

        return new GetDashboardInsiderResult(true, new DashboardInsiderPageDto(totalCount, items));
    }

    private async Task<List<Guid>> ApplyTickerFilter(List<Guid> sourceStockIds, string[]? tickers, CancellationToken ct)
    {
        var requested = tickers?
            .Where(t => !string.IsNullOrWhiteSpace(t))
            .Select(t => t.Trim().ToUpper())
            .Distinct()
            .ToList();

        if (requested is null || requested.Count == 0)
            return sourceStockIds;

        var filterIds = (await stockRepository.GetTickerIdMapAsync(requested, ct)).Values.ToHashSet();
        return sourceStockIds.Where(filterIds.Contains).ToList();
    }

    private static string TargetKey(Guid stockId, DateTime transactionDate) => $"{stockId}:{transactionDate:yyyy-MM-dd}";
}
