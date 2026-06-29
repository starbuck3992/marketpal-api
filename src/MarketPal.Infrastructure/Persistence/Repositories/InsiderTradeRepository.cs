using MarketPal.Application.Common.Interfaces;
using MarketPal.Domain.Financials;
using Microsoft.EntityFrameworkCore;

namespace MarketPal.Infrastructure.Persistence.Repositories;

public class InsiderTradeRepository : RepositoryBase<InsiderTrade>, IInsiderTradeRepository
{
    private readonly AppDbContext _context;

    public InsiderTradeRepository(AppDbContext context) : base(context)
    {
        _context = context;
    }

    public async Task<HashSet<string>> GetExistingUrlsAsync(
        IEnumerable<string> urls, CancellationToken ct = default)
    {
        var urlList = urls.ToList();
        var existing = await _context.InsiderTrades
            .Where(e => urlList.Contains(e.Url))
            .Select(e => e.Url)
            .ToListAsync(ct);

        return existing.ToHashSet();
    }

    public async Task<HashSet<(string Url, decimal SecuritiesTransacted, DateTime TransactionDate, string? SecurityName)>>
        GetExistingCompositeKeysAsync(Guid stockId, IEnumerable<string> urls, CancellationToken ct = default)
    {
        var urlList = urls.ToList();
        var existing = await _context.InsiderTrades
            .Where(e => e.StockId == stockId && urlList.Contains(e.Url))
            .Select(e => new { e.Url, e.SecuritiesTransacted, e.TransactionDate, e.SecurityName })
            .ToListAsync(ct);
        return existing.Select(e => (e.Url, e.SecuritiesTransacted, e.TransactionDate, e.SecurityName)).ToHashSet();
    }

    public async Task<int> CountByStockIdAsync(Guid stockId, CancellationToken ct = default)
    {
        return await _context.InsiderTrades
            .Where(e => e.StockId == stockId)
            .CountAsync(ct);
    }

    public async Task<List<InsiderTrade>> GetByStockIdAsync(
        Guid stockId, DateTime from, DateTime to, CancellationToken ct = default)
    {
        return await _context.InsiderTrades
            .Where(e => e.StockId == stockId)
            .Where(e => e.TransactionDate >= from && e.TransactionDate <= to).ToListAsync(ct);
    }

    public async Task<InsiderTrade?> GetByIdWithStockAsync(Guid id, CancellationToken ct = default)
    {
        return await _context.InsiderTrades
            .AsNoTracking()
            .Include(e => e.Stock)
            .SingleOrDefaultAsync(e => e.Id == id, ct);
    }

    public async Task<(List<InsiderTrade> Items, int TotalCount)> GetByStockIdsPagedAsync(
        IEnumerable<Guid> stockIds, int skip, int take, CancellationToken ct = default)
    {
        var ids = stockIds.ToList();
        if (ids.Count == 0) return ([], 0);

        var baseQuery = _context.InsiderTrades
            .AsNoTracking()
            .Where(e => ids.Contains(e.StockId));

        var total = await baseQuery.CountAsync(ct);
        if (total == 0) return ([], 0);

        var items = await baseQuery
            .Include(e => e.Stock)
            .OrderByDescending(e => e.FilingDate)
            .ThenBy(e => e.Id) // stable tiebreaker so paging is deterministic across equal filing dates
            .Skip(skip)
            .Take(take)
            .ToListAsync(ct);

        return (items, total);
    }

    public async Task<List<InsiderTrade>> GetTopOpenMarketByValueByStockIdsAsync(
        IEnumerable<Guid> stockIds, DateTime filedSince, int limit, CancellationToken ct = default)
    {
        var ids = stockIds.ToList();
        if (ids.Count == 0 || limit <= 0) return [];

        return await _context.InsiderTrades
            .AsNoTracking()
            .Include(e => e.Stock)
            .Where(e => ids.Contains(e.StockId) && e.FilingDate >= filedSince)
            // Open-market conviction trades only: P = purchase, S = sale. Excludes RSU vesting / option
            // exercises / conversions / awards / gifts / tax-withholding (M/C/X/O/A/F/G/D), which carry a
            // $0 (or non-discretionary) transaction price and aren't a conviction signal — they'd
            // otherwise pollute a value-ranked strip with $0 rows. The filter must run in SQL before
            // Take(limit), so a thin all-compensation history yields fewer rows rather than $0 noise.
            .Where(e => e.TransactionType.StartsWith("P") || e.TransactionType.StartsWith("S"))
            .OrderByDescending(e => e.SecuritiesTransacted * e.Price)
            .ThenByDescending(e => e.FilingDate)
            .Take(limit)
            .ToListAsync(ct);
    }
}
