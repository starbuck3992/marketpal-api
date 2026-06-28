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
    IAiSummaryRepository aiSummaryRepository,
    IDashboardReadRepository dashboardReadRepository)
    : IRequestHandler<GetDashboardEarningsQuery, GetDashboardEarningsResult>
{
    private const int LookaheadDays = 14;

    // Earnings → report matching. Revenue is the anchor (GAAP on both sides); a small relative tolerance
    // absorbs restatements/rounding. The report's period-end must be within ~4 months before the
    // announcement so a not-yet-filed quarter doesn't match the prior one.
    private const int MaxReportAgeDays = 120;
    private const decimal RevenueTolerance = 0.01m; // 1% relative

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

        // Per-user read state for this page's events.
        var read = await dashboardReadRepository.GetReadItemIdsAsync(
            request.UserId, DashboardItemTypes.Earnings, earnings.Select(e => e.Id), ct);

        // Resolve each reported row to its 10-Q/10-K report by a revenue value-match (with tolerance)
        // against the quarterly income statements, guarded to a recent period-end window. Unmatched rows
        // (report not filed/imported yet, or no candidate in range) keep null FiscalYear/Period.
        var reportMatches = await ResolveReportMatches(earnings, ct);

        var items = earnings.Select(e =>
        {
            var key = TargetKey(e.StockId, e.Date);

            int? fiscalYear = null;
            string? period = null;
            if (reportMatches.TryGetValue(e.Id, out var match))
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
                AiSummaryUnlocked: unlocked.Contains(key),
                IsRead: read.Contains(e.Id));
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
    /// Resolves each reported earnings row to its 10-Q/10-K report (FiscalYear, Period), keyed by the
    /// earnings row Id. A row matches the quarterly income statement for the same stock whose period-end
    /// is within <see cref="MaxReportAgeDays"/> before the announcement and whose Revenue is within
    /// <see cref="RevenueTolerance"/> of the announced revenue. Revenue is the anchor (GAAP on both
    /// sides); EpsDiluted and period-end recency only break ties — announced EPS is often adjusted/non-GAAP
    /// and diverges legitimately. Rows with no revenue, or no candidate in range/tolerance, stay unmatched.
    /// </summary>
    private async Task<Dictionary<Guid, (int FiscalYear, string Period)>> ResolveReportMatches(
        List<Domain.Financials.EarningsCalendar> earnings, CancellationToken ct)
    {
        var reported = earnings.Where(e => e.RevenueActual is not null).ToList();

        var result = new Dictionary<Guid, (int, string)>();
        if (reported.Count == 0)
            return result;

        var stockIds = reported.Select(e => e.StockId).Distinct().ToList();
        var periodEndFrom = reported.Min(e => e.Date).AddDays(-MaxReportAgeDays);
        var periodEndTo = reported.Max(e => e.Date);

        var candidates = await incomeStatementRepository.GetQuarterlyMatchCandidatesAsync(
            stockIds, periodEndFrom, periodEndTo, ct);
        var byStock = candidates.ToLookup(c => c.StockId);

        foreach (var e in reported)
        {
            var rev = e.RevenueActual!.Value;
            var windowFrom = e.Date.AddDays(-MaxReportAgeDays);
            var toleranceBand = Math.Abs(rev) * RevenueTolerance;

            var best = byStock[e.StockId]
                .Where(c => c.PeriodEnd >= windowFrom && c.PeriodEnd <= e.Date
                            && Math.Abs(c.Revenue - rev) <= toleranceBand)
                .OrderBy(c => Math.Abs(c.Revenue - rev))                                  // closest revenue
                .ThenBy(c => e.EpsActual is { } eps ? Math.Abs(c.EpsDiluted - eps) : 0m)  // EPS tiebreak when present
                .ThenByDescending(c => c.PeriodEnd)                                       // most recent period-end
                .FirstOrDefault();

            if (best is not null)
                result[e.Id] = (best.FiscalYear, best.Period);
        }

        return result;
    }
}
