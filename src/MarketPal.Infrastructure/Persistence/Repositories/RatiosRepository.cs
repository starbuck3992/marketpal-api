using MarketPal.Application.Common.Interfaces;
using MarketPal.Domain.Financials;
using Microsoft.EntityFrameworkCore;

namespace MarketPal.Infrastructure.Persistence.Repositories;

public class RatiosRepository : RepositoryBase<Ratios>, IRatiosRepository
{
    private readonly AppDbContext _context;

    public RatiosRepository(AppDbContext context) : base(context)
    {
        _context = context;
    }

    public async Task<List<Ratios>> GetByStockIdAsync(Guid stockId, List<string> periods, int fiscalYearFrom, CancellationToken ct = default)
    {
        return await _context.Ratios
            .AsNoTracking()
            .Where(r => r.StockId == stockId && periods.Contains(r.Period) && r.FiscalYear >= fiscalYearFrom)
            .OrderByDescending(r => r.Date)
            .ToListAsync(ct);
    }

    public async Task<int> CountByStockIdAsync(Guid stockId, CancellationToken ct = default)
    {
        return await _context.Ratios
            .Where(r => r.StockId == stockId)
            .CountAsync(ct);
    }

    public async Task<HashSet<(Guid StockId, int FiscalYear, string Period)>> GetExistingKeysAsync(
        Guid stockId, CancellationToken ct = default)
    {
        var keys = await _context.Ratios
            .AsNoTracking()
            .Where(r => r.StockId == stockId)
            .Select(r => new { r.StockId, r.FiscalYear, r.Period })
            .ToListAsync(ct);
        return keys.Select(k => (k.StockId, k.FiscalYear, k.Period)).ToHashSet();
    }
}
