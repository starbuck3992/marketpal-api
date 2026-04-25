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

    public async Task<(int Deleted, int Inserted)> ReplaceForStocksInRangeAsync(
        IEnumerable<Guid> stockIds,
        DateOnly from,
        DateOnly to,
        List<EarningsCalendar> newRecords,
        CancellationToken ct = default)
    {
        if (newRecords.Count == 0) return (0, 0);
        var ids = stockIds.ToList();
        if (ids.Count == 0) return (0, 0);

        var existing = await _context.EarningsCalendars
            .Where(e => ids.Contains(e.StockId) && e.Date >= from && e.Date <= to)
            .ToListAsync(ct);

        _context.EarningsCalendars.RemoveRange(existing);
        _context.EarningsCalendars.AddRange(newRecords);
        await _context.SaveChangesAsync(ct);

        return (existing.Count, newRecords.Count);
    }
}
