using MarketPal.Application.Common.Interfaces;
using MarketPal.Domain.Financials;
using Microsoft.EntityFrameworkCore;

namespace MarketPal.Infrastructure.Persistence.Repositories;

public class EarningsCalendarRepository : RepositoryBase<EarningsCalendar>, IEarningsCalendarRepository
{
    private readonly AppDbContext _context;

    public EarningsCalendarRepository(AppDbContext context) : base(context)
    {
        _context = context;
    }

    public async Task<List<EarningsCalendar>> GetByStockIdsAndDateRangeAsync(
        IEnumerable<Guid> stockIds, DateOnly from, DateOnly to, CancellationToken ct = default)
    {
        var ids = stockIds.ToList();
        return await _context.EarningsCalendars
            .Where(e => ids.Contains(e.StockId) && e.Date >= from && e.Date <= to)
            .ToListAsync(ct);
    }

    public async Task<List<EarningsCalendar>> GetByDateRangeAsync(
        DateOnly from, DateOnly to, IEnumerable<string>? tickers = null, CancellationToken ct = default)
    {
        var query = _context.EarningsCalendars
            .AsNoTracking()
            .Include(e => e.Stock)
                .ThenInclude(s => s.Quote)
            .Where(e => e.Date >= from && e.Date <= to);

        if (tickers is not null)
        {
            var normalized = tickers.Select(t => t.ToUpper()).ToList();
            query = query.Where(e => normalized.Contains(e.Stock.Ticker.ToUpper()));
        }

        return await query
            .OrderBy(e => e.Date)
            .ToListAsync(ct);
    }
}
