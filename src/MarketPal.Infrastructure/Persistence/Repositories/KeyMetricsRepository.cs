using MarketPal.Application.Common.Interfaces;
using MarketPal.Domain.Financials;
using Microsoft.EntityFrameworkCore;

namespace MarketPal.Infrastructure.Persistence.Repositories;

public class KeyMetricsRepository : RepositoryBase<KeyMetrics>, IKeyMetricsRepository
{
    private readonly AppDbContext _context;

    public KeyMetricsRepository(AppDbContext context) : base(context)
    {
        _context = context;
    }

    public async Task<List<KeyMetrics>> GetByStockIdAsync(Guid stockId, List<string> periods, int fiscalYearFrom, CancellationToken ct = default)
    {
        return await _context.KeyMetrics
            .AsNoTracking()
            .Where(k => k.StockId == stockId && periods.Contains(k.Period) && k.FiscalYear >= fiscalYearFrom)
            .OrderByDescending(k => k.Date)
            .ToListAsync(ct);
    }

    public async Task<int> CountByStockIdAsync(Guid stockId, CancellationToken ct = default)
    {
        return await _context.KeyMetrics
            .Where(k => k.StockId == stockId)
            .CountAsync(ct);
    }

    public async Task<HashSet<(Guid StockId, int FiscalYear, string Period)>> GetExistingKeysAsync(
        Guid stockId, CancellationToken ct = default)
    {
        var keys = await _context.KeyMetrics
            .AsNoTracking()
            .Where(k => k.StockId == stockId)
            .Select(k => new { k.StockId, k.FiscalYear, k.Period })
            .ToListAsync(ct);
        return keys.Select(k => (k.StockId, k.FiscalYear, k.Period)).ToHashSet();
    }
}
