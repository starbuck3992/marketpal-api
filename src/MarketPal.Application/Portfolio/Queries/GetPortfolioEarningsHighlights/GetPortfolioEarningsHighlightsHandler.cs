using MarketPal.Application.Common;
using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Portfolio.Dtos;
using MediatR;

namespace MarketPal.Application.Portfolio.Queries.GetPortfolioEarningsHighlights;

public class GetPortfolioEarningsHighlightsHandler(
    IPortfolioRepository portfolioRepository,
    IEarningsCalendarRepository earningsCalendarRepository,
    IAiSummaryRepository aiSummaryRepository)
    : IRequestHandler<GetPortfolioEarningsHighlightsQuery, List<DashboardEarningsItemDto>>
{
    private const int MaxLimit = 50; // defensive cap so a caller can't request an unbounded list

    public async Task<List<DashboardEarningsItemDto>> Handle(
        GetPortfolioEarningsHighlightsQuery request, CancellationToken ct)
    {
        var stockIds = await portfolioRepository.GetHoldingStockIdsAsync(request.UserId, ct);
        if (stockIds.Count == 0)
            return [];

        var limit = Math.Clamp(request.Limit, 1, MaxLimit);

        // The most recent N reported earnings across the portfolio — count-bounded, Take in SQL.
        var top = await earningsCalendarRepository.GetRecentReportedByStockIdsAsync(stockIds, limit, ct);
        if (top.Count == 0)
            return [];

        var targetKeys = top.Select(e => $"{e.StockId}:{e.Date:yyyy-MM-dd}").ToList();
        var available = await aiSummaryRepository.GetExistingTargetKeysAsync(AiSummaryTypes.Earnings, targetKeys, ct);

        return top.Select(e => new DashboardEarningsItemDto(
            Id: e.Id,
            StockId: e.StockId,
            Ticker: e.Stock.Ticker,
            Date: e.Date,
            EpsSurprisePct: EarningsSurpriseCalculator.SurprisePct(e.EpsActual, e.EpsEstimated),
            RevenueSurprisePct: EarningsSurpriseCalculator.SurprisePct(e.RevenueActual, e.RevenueEstimated),
            AiSummaryAvailable: available.Contains($"{e.StockId}:{e.Date:yyyy-MM-dd}"))).ToList();
    }
}
