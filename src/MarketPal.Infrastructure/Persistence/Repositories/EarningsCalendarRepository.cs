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

    public async Task<(List<EarningsCalendar> Items, int TotalCount)> GetByStockIdsPagedAsync(
        IEnumerable<Guid> stockIds, DateOnly maxDate, int skip, int take, CancellationToken ct = default)
    {
        var ids = stockIds.ToList();
        if (ids.Count == 0) return ([], 0);

        var baseQuery = _context.EarningsCalendars
            .AsNoTracking()
            .Where(e => ids.Contains(e.StockId) && e.Date <= maxDate);

        var total = await baseQuery.CountAsync(ct);
        if (total == 0) return ([], 0);

        var items = await baseQuery
            .Include(e => e.Stock)
            .OrderByDescending(e => e.Date)
            .ThenBy(e => e.Id) // stable tiebreaker so paging is deterministic across equal dates
            .Skip(skip)
            .Take(take)
            .ToListAsync(ct);

        return (items, total);
    }

    public async Task<EarningsCalendar?> GetByIdWithStockAsync(Guid id, CancellationToken ct = default)
    {
        return await _context.EarningsCalendars
            .AsNoTracking()
            .Include(e => e.Stock)
            .SingleOrDefaultAsync(e => e.Id == id, ct);
    }

    public async Task<EarningsCalendar?> GetByStockAndDateAsync(Guid stockId, DateOnly date, CancellationToken ct = default)
    {
        return await _context.EarningsCalendars
            .AsNoTracking()
            .Include(e => e.Stock)
            .SingleOrDefaultAsync(e => e.StockId == stockId && e.Date == date, ct);
    }

    public async Task<List<EarningsCalendar>> GetRecentReportedByStockIdsAsync(
        IEnumerable<Guid> stockIds, int limit, CancellationToken ct = default)
    {
        var ids = stockIds.ToList();
        if (ids.Count == 0 || limit <= 0) return [];

        return await _context.EarningsCalendars
            .AsNoTracking()
            .Include(e => e.Stock)
            .Where(e => ids.Contains(e.StockId)
                        && (e.EpsActual != null || e.RevenueActual != null))
            .OrderByDescending(e => e.Date)
            .Take(limit)
            .ToListAsync(ct);
    }

    public async Task<(int Deleted, int Inserted, int Updated)> UpsertForStocksInRangeAsync(
        IEnumerable<Guid> stockIds,
        DateOnly from,
        DateOnly to,
        List<EarningsCalendar> records,
        CancellationToken ct = default)
    {
        var ids = stockIds.ToList();
        if (ids.Count == 0) return (0, 0, 0);

        // Upsert on the natural key (StockId, Date), preserving Id/CreatedAt so ActualsLandedAt (and any
        // alert-fire keyed on the row) survives re-imports. Stale in-range rows FMP no longer reports are
        // still deleted (FMP can shift a ticker's earnings date between imports).
        var existing = await _context.EarningsCalendars
            .AsNoTracking()
            .Where(e => ids.Contains(e.StockId) && e.Date >= from && e.Date <= to)
            .Select(e => new { e.Id, e.StockId, e.Date, e.CreatedAt, e.ActualsLandedAt })
            .ToListAsync(ct);

        var existingByKey = existing.ToDictionary(e => (e.StockId, e.Date));
        var newKeys = records.Select(r => (r.StockId, r.Date)).ToHashSet();
        var now = DateTime.UtcNow;

        var toInsert = new List<EarningsCalendar>();
        var toUpdate = new List<EarningsCalendar>();

        foreach (var r in records)
        {
            var hasActuals = r.EpsActual is not null || r.RevenueActual is not null;
            if (existingByKey.TryGetValue((r.StockId, r.Date), out var old))
            {
                r.Id = old.Id;
                r.CreatedAt = old.CreatedAt;
                // Keep an earlier stamp; otherwise stamp the moment actuals first appear (null → non-null).
                r.ActualsLandedAt = old.ActualsLandedAt ?? (hasActuals ? now : null);
                r.UpdatedAt = now;
                toUpdate.Add(r);
            }
            else
            {
                r.ActualsLandedAt = hasActuals ? now : null;
                r.UpdatedAt = now;
                toInsert.Add(r);
            }
        }

        var toDeleteIds = existing
            .Where(e => !newKeys.Contains((e.StockId, e.Date)))
            .Select(e => e.Id)
            .ToList();

        if (toDeleteIds.Count > 0)
            await _context.EarningsCalendars.Where(e => toDeleteIds.Contains(e.Id)).ExecuteDeleteAsync(ct);

        if (toInsert.Count > 0) _context.EarningsCalendars.AddRange(toInsert);
        if (toUpdate.Count > 0) _context.EarningsCalendars.UpdateRange(toUpdate);
        if (toInsert.Count > 0 || toUpdate.Count > 0) await _context.SaveChangesAsync(ct);

        return (toDeleteIds.Count, toInsert.Count, toUpdate.Count);
    }
}
