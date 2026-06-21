using MarketPal.Application.Common;
using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Portfolio.Dtos;
using MediatR;

namespace MarketPal.Application.Portfolio.Queries.GetPortfolioEarnings;

public class GetPortfolioEarningsHandler(
    IPortfolioRepository portfolioRepository,
    IStockRepository stockRepository,
    IEarningsCalendarRepository earningsCalendarRepository,
    IAiSummaryRepository aiSummaryRepository)
    : IRequestHandler<GetPortfolioEarningsQuery, PortfolioEarningsPageDto>
{
    private const int LookaheadDays = 14;

    public async Task<PortfolioEarningsPageDto> Handle(GetPortfolioEarningsQuery request, CancellationToken ct)
    {
        var stockIds = await portfolioRepository.GetHoldingStockIdsAsync(request.UserId, ct);
        if (stockIds.Count == 0)
            return new PortfolioEarningsPageDto(0, []);

        // Optional ticker filter — narrow to the intersection of holdings and the requested tickers.
        var effectiveStockIds = await ApplyTickerFilter(stockIds, request.Tickers, ct);
        if (effectiveStockIds.Count == 0)
            return new PortfolioEarningsPageDto(0, []);

        var maxDate = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(LookaheadDays);
        var skip = request.Page * request.Limit;

        var (earnings, totalCount) = await earningsCalendarRepository.GetByStockIdsPagedAsync(
            effectiveStockIds, maxDate, skip, request.Limit, ct);
        if (earnings.Count == 0)
            return new PortfolioEarningsPageDto(totalCount, []);

        // AI-summary flags only for this page's events.
        var targetKeys = earnings.Select(e => TargetKey(e.StockId, e.Date)).ToList();
        var available = await aiSummaryRepository.GetExistingTargetKeysAsync(AiSummaryTypes.Earnings, targetKeys, ct);
        var unlocked = await aiSummaryRepository.GetUnlockedTargetKeysAsync(request.UserId, AiSummaryTypes.Earnings, targetKeys, ct);

        var items = earnings.Select(e =>
        {
            var key = TargetKey(e.StockId, e.Date);
            return new PortfolioEarningsDto(
                Id: e.Id,
                StockId: e.StockId,
                Ticker: e.Stock.Ticker,
                CompanyName: e.Stock.Name,
                Date: e.Date,
                AnnouncementTime: e.AnnouncementTime,
                Reported: e.EpsActual is not null || e.RevenueActual is not null,
                EpsActual: e.EpsActual,
                EpsEstimated: e.EpsEstimated,
                EpsSurprisePct: EarningsSurpriseCalculator.SurprisePct(e.EpsActual, e.EpsEstimated),
                RevenueActual: e.RevenueActual,
                RevenueEstimated: e.RevenueEstimated,
                RevenueSurprisePct: EarningsSurpriseCalculator.SurprisePct(e.RevenueActual, e.RevenueEstimated),
                AiSummaryAvailable: available.Contains(key),
                AiSummaryUnlocked: unlocked.Contains(key));
        }).ToList();

        return new PortfolioEarningsPageDto(totalCount, items);
    }

    private async Task<List<Guid>> ApplyTickerFilter(List<Guid> holdingStockIds, string[]? tickers, CancellationToken ct)
    {
        var requested = tickers?
            .Where(t => !string.IsNullOrWhiteSpace(t))
            .Select(t => t.Trim().ToUpper())
            .Distinct()
            .ToList();

        if (requested is null || requested.Count == 0)
            return holdingStockIds;

        var filterIds = (await stockRepository.GetTickerIdMapAsync(requested, ct)).Values.ToHashSet();
        return holdingStockIds.Where(filterIds.Contains).ToList();
    }

    private static string TargetKey(Guid stockId, DateOnly date) => $"{stockId}:{date:yyyy-MM-dd}";
}
