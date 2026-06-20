using MarketPal.Domain.Financials;

namespace MarketPal.Application.Common.Interfaces;

public interface IEarningsCalendarRepository : IRepository<EarningsCalendar>
{
    Task<List<EarningsCalendar>> GetByDateRangeAsync(
        DateOnly from, DateOnly to, IEnumerable<string>? tickers = null, CancellationToken ct = default);

    /// <summary>
    /// Paged earnings for the given stocks up to <paramref name="maxDate"/> (no lower bound, so all
    /// history is reachable), newest first, Stock included. Returns the page slice plus the total
    /// matching count. Ordered Date desc then Id for stable paging.
    /// </summary>
    Task<(List<EarningsCalendar> Items, int TotalCount)> GetByStockIdsPagedAsync(
        IEnumerable<Guid> stockIds, DateOnly maxDate, int skip, int take, CancellationToken ct = default);

    /// <summary>A single earnings event by its natural key (StockId, Date), with Stock included.</summary>
    Task<EarningsCalendar?> GetByStockIdAndDateAsync(Guid stockId, DateOnly date, CancellationToken ct = default);

    /// <summary>
    /// The most recent <paramref name="limit"/> already-reported (actuals present) earnings across
    /// the given stocks, newest first, Stock included. Used by the dashboard highlights strip —
    /// count-bounded rather than date-windowed. The Take is applied in SQL.
    /// </summary>
    Task<List<EarningsCalendar>> GetRecentReportedByStockIdsAsync(
        IEnumerable<Guid> stockIds, int limit, CancellationToken ct = default);

    /// <summary>
    /// Replaces earnings rows for the given stocks in the given date range.
    /// Deletes all existing rows where StockId ∈ stockIds AND Date ∈ [from, to], then
    /// inserts <paramref name="newRecords"/>. Used by the FMP import to handle date
    /// shifts (FMP can move a ticker's earnings date between imports — without delete,
    /// stale rows accumulate).
    /// </summary>
    Task<(int Deleted, int Inserted)> ReplaceForStocksInRangeAsync(
        IEnumerable<Guid> stockIds,
        DateOnly from,
        DateOnly to,
        List<EarningsCalendar> newRecords,
        CancellationToken ct = default);
}
