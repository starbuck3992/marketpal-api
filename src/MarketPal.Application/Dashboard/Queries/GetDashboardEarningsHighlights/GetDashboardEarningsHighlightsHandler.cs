using MarketPal.Application.Common;
using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Dashboard.Dtos;
using MediatR;

namespace MarketPal.Application.Dashboard.Queries.GetDashboardEarningsHighlights;

public class GetDashboardEarningsHighlightsHandler(
    IDashboardSourceResolver sourceResolver,
    IEarningsCalendarRepository earningsCalendarRepository,
    IAiSummaryRepository aiSummaryRepository,
    IDashboardReadRepository dashboardReadRepository)
    : IRequestHandler<GetDashboardEarningsHighlightsQuery, GetDashboardEarningsHighlightsResult>
{
    private const int MaxLimit = 50; // defensive cap so a caller can't request an unbounded list

    public async Task<GetDashboardEarningsHighlightsResult> Handle(
        GetDashboardEarningsHighlightsQuery request, CancellationToken ct)
    {
        var source = await sourceResolver.ResolveAsync(request.UserId, request.WatchlistId, ct);
        if (!source.Found)
            return new GetDashboardEarningsHighlightsResult(SourceFound: false, []);

        if (source.StockIds.Count == 0)
            return new GetDashboardEarningsHighlightsResult(true, []);

        var limit = Math.Clamp(request.Limit, 1, MaxLimit);

        // Most recent N reported earnings across the source — count-bounded, Take in SQL.
        var top = await earningsCalendarRepository.GetRecentReportedByStockIdsAsync(source.StockIds, limit, ct);
        if (top.Count == 0)
            return new GetDashboardEarningsHighlightsResult(true, []);

        var targetKeys = top.Select(e => $"{e.StockId}:{e.Date:yyyy-MM-dd}").ToList();
        var available = await aiSummaryRepository.GetExistingTargetKeysAsync(AiSummaryTypes.Earnings, targetKeys, ct);
        var read = await dashboardReadRepository.GetReadItemIdsAsync(
            request.UserId, DashboardItemTypes.Earnings, top.Select(e => e.Id), ct);

        var items = top.Select(e => new DashboardEarningsItemDto(
            Id: e.Id,
            StockId: e.StockId,
            Ticker: e.Stock.Ticker,
            Date: e.Date,
            EpsSurprisePct: EarningsSurpriseCalculator.SurprisePct(e.EpsActual, e.EpsEstimated),
            RevenueSurprisePct: EarningsSurpriseCalculator.SurprisePct(e.RevenueActual, e.RevenueEstimated),
            AiSummaryAvailable: available.Contains($"{e.StockId}:{e.Date:yyyy-MM-dd}"),
            IsRead: read.Contains(e.Id))).ToList();

        return new GetDashboardEarningsHighlightsResult(true, items);
    }
}
