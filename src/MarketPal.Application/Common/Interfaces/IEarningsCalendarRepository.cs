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

    /// <summary>A single earnings event by its row id, with Stock included.</summary>
    Task<EarningsCalendar?> GetByIdWithStockAsync(Guid id, CancellationToken ct = default);

    /// <summary>A single earnings event by its natural key (StockId, Date), with Stock included.</summary>
    Task<EarningsCalendar?> GetByStockAndDateAsync(Guid stockId, DateOnly date, CancellationToken ct = default);

    /// <summary>
    /// The most recent <paramref name="limit"/> already-reported (actuals present) earnings across
    /// the given stocks, newest first, Stock included. Used by the dashboard highlights strip —
    /// count-bounded rather than date-windowed. The Take is applied in SQL.
    /// </summary>
    Task<List<EarningsCalendar>> GetRecentReportedByStockIdsAsync(
        IEnumerable<Guid> stockIds, int limit, CancellationToken ct = default);

    /// <summary>
    /// Upserts earnings rows for the given stocks in the given date range on the natural key (StockId, Date):
    /// existing rows are updated in place (Id/CreatedAt preserved), new rows inserted, and in-range rows FMP no
    /// longer reports are deleted (FMP can shift a ticker's earnings date). Stamps <c>ActualsLandedAt</c> the
    /// moment a row's actuals first appear (null → non-null) and preserves any earlier stamp — the alert
    /// evaluator's "earnings actuals landed" signal.
    /// </summary>
    Task<(int Deleted, int Inserted, int Updated)> UpsertForStocksInRangeAsync(
        IEnumerable<Guid> stockIds,
        DateOnly from,
        DateOnly to,
        List<EarningsCalendar> records,
        CancellationToken ct = default);
}
