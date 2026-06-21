using MarketPal.Application.Common;
using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Dashboard.Dtos;
using MediatR;

namespace MarketPal.Application.Dashboard.Queries.GetDashboardEarnings;

public class GetDashboardEarningsHandler(
    IDashboardSourceResolver sourceResolver,
    IStockRepository stockRepository,
    IEarningsCalendarRepository earningsCalendarRepository,
    IAiSummaryRepository aiSummaryRepository)
    : IRequestHandler<GetDashboardEarningsQuery, GetDashboardEarningsResult>
{
    private const int LookaheadDays = 14;
    private static readonly DashboardEarningsPageDto Empty = new(0, []);

    public async Task<GetDashboardEarningsResult> Handle(GetDashboardEarningsQuery request, CancellationToken ct)
    {
        var source = await sourceResolver.ResolveAsync(request.UserId, request.WatchlistId, ct);
        if (!source.Found)
            return new GetDashboardEarningsResult(SourceFound: false, Empty);

        if (source.StockIds.Count == 0)
            return new GetDashboardEarningsResult(true, Empty);

        // Optional ticker filter — narrow to the intersection of the source and the requested tickers.
        var effectiveStockIds = await ApplyTickerFilter(source.StockIds, request.Tickers, ct);
        if (effectiveStockIds.Count == 0)
            return new GetDashboardEarningsResult(true, Empty);

        var maxDate = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(LookaheadDays);
        var skip = request.Page * request.Limit;

        var (earnings, totalCount) = await earningsCalendarRepository.GetByStockIdsPagedAsync(
            effectiveStockIds, maxDate, skip, request.Limit, ct);
        if (earnings.Count == 0)
            return new GetDashboardEarningsResult(true, new DashboardEarningsPageDto(totalCount, []));

        // AI-summary flags only for this page's events.
        var targetKeys = earnings.Select(e => TargetKey(e.StockId, e.Date)).ToList();
        var available = await aiSummaryRepository.GetExistingTargetKeysAsync(AiSummaryTypes.Earnings, targetKeys, ct);
        var unlocked = await aiSummaryRepository.GetUnlockedTargetKeysAsync(request.UserId, AiSummaryTypes.Earnings, targetKeys, ct);

        var items = earnings.Select(e =>
        {
            var key = TargetKey(e.StockId, e.Date);
            return new DashboardEarningsDto(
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

        return new GetDashboardEarningsResult(true, new DashboardEarningsPageDto(totalCount, items));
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

    private static string TargetKey(Guid stockId, DateOnly date) => $"{stockId}:{date:yyyy-MM-dd}";
}
