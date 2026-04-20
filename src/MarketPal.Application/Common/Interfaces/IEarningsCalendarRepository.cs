using MarketPal.Domain.Financials;

namespace MarketPal.Application.Common.Interfaces;

public interface IEarningsCalendarRepository : IRepository<EarningsCalendar>
{
    Task<List<EarningsCalendar>> GetByStockIdsAndDateRangeAsync(
        IEnumerable<Guid> stockIds, DateOnly from, DateOnly to, CancellationToken ct = default);

    Task<List<EarningsCalendar>> GetByDateRangeAsync(
        DateOnly from, DateOnly to, IEnumerable<string>? tickers = null, CancellationToken ct = default);
}
