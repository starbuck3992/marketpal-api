using MarketPal.Application.Common;
using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Dashboard.Dtos;
using MediatR;

namespace MarketPal.Application.Dashboard.Queries.GetDashboardEarnings;

public class GetDashboardEarningsHandler(
    IDashboardSourceResolver sourceResolver,
    IStockRepository stockRepository,
    IEarningsCalendarRepository earningsCalendarRepository,
    IIncomeStatementRepository incomeStatementRepository,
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

        // Resolve each reported row to its 10-Q/10-K report by exact (Revenue, EpsDiluted) value match
        // against the quarterly income statements. Unmatched rows (report not filed/imported yet, or no
        // exact match) keep null FiscalYear/Period.
        var reportMatches = await ResolveReportMatches(earnings, ct);

        var items = earnings.Select(e =>
        {
            var key = TargetKey(e.StockId, e.Date);

            int? fiscalYear = null;
            string? period = null;
            if (e.RevenueActual is { } rev && e.EpsActual is { } eps
                && reportMatches.TryGetValue((e.StockId, rev, eps), out var match))
            {
                fiscalYear = match.FiscalYear;
                period = match.Period;
            }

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
                FiscalYear: fiscalYear,
                Period: period,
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

    /// <summary>
    /// Builds the exact (StockId, Revenue, EpsDiluted) → (FiscalYear, Period) lookup for the page's
    /// reported rows. Only rows with both RevenueActual and EpsActual present can be matched; the
    /// income-statement query is scoped to those stocks + revenue values so the candidate set is small.
    /// </summary>
    private async Task<Dictionary<(Guid StockId, decimal Revenue, decimal EpsDiluted), (int FiscalYear, string Period)>>
        ResolveReportMatches(List<Domain.Financials.EarningsCalendar> earnings, CancellationToken ct)
    {
        var reported = earnings
            .Where(e => e.RevenueActual is not null && e.EpsActual is not null)
            .ToList();

        var lookup = new Dictionary<(Guid, decimal, decimal), (int, string)>();
        if (reported.Count == 0)
            return lookup;

        var stockIds = reported.Select(e => e.StockId).Distinct().ToList();
        var revenues = reported.Select(e => e.RevenueActual!.Value).Distinct().ToList();

        var matches = await incomeStatementRepository.GetQuarterlyMatchesByValueAsync(stockIds, revenues, ct);
        foreach (var m in matches)
            lookup.TryAdd((m.StockId, m.Revenue, m.EpsDiluted), (m.FiscalYear, m.Period));

        return lookup;
    }
}
