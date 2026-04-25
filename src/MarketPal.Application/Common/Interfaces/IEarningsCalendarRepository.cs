using MarketPal.Domain.Financials;

namespace MarketPal.Application.Common.Interfaces;

public interface IEarningsCalendarRepository : IRepository<EarningsCalendar>
{
    Task<List<EarningsCalendar>> GetByDateRangeAsync(
        DateOnly from, DateOnly to, IEnumerable<string>? tickers = null, CancellationToken ct = default);

    /// <summary>
    /// Atomically replaces earnings rows for the given stocks in the given date range.
    /// Deletes all existing rows where StockId ∈ stockIds AND Date ∈ [from, to], then
    /// inserts <paramref name="newRecords"/>. Used by the FMP import to handle date
    /// shifts (FMP can move a ticker's earnings date between imports — without delete,
    /// stale rows accumulate). Caller is responsible for serializing concurrent invocations.
    /// </summary>
    Task<(int Deleted, int Inserted)> ReplaceForStocksInRangeAsync(
        IEnumerable<Guid> stockIds,
        DateOnly from,
        DateOnly to,
        List<EarningsCalendar> newRecords,
        CancellationToken ct = default);
}
