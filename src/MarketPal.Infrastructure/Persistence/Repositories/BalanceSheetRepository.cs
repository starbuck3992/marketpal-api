using MarketPal.Application.Common.Interfaces;
using MarketPal.Domain.Financials;
using Microsoft.EntityFrameworkCore;

namespace MarketPal.Infrastructure.Persistence.Repositories;

public class BalanceSheetRepository : RepositoryBase<BalanceSheet>, IBalanceSheetRepository
{
    private readonly AppDbContext _context;

    public BalanceSheetRepository(AppDbContext context) : base(context)
    {
        _context = context;
    }

    public async Task<List<BalanceSheet>> GetByStockIdsAndPeriodsAsync(
        List<Guid> stockIds, int year, List<string> periods, CancellationToken ct = default)
    {
        return await _context.BalanceSheets
            .Where(b => stockIds.Contains(b.StockId) && b.FiscalYear == year && periods.Contains(b.Period))
            .ToListAsync(ct);
    }

    public async Task<HashSet<(Guid StockId, int FiscalYear, string Period)>> GetExistingKeysAsync(
        List<Guid> stockIds, int year, List<string> periods, CancellationToken ct = default)
    {
        var keys = await _context.BalanceSheets
            .AsNoTracking()
            .Where(b => stockIds.Contains(b.StockId) && b.FiscalYear == year && periods.Contains(b.Period))
            .Select(b => new { b.StockId, b.FiscalYear, b.Period })
            .ToListAsync(ct);
        return keys.Select(k => (k.StockId, k.FiscalYear, k.Period)).ToHashSet();
    }

    public async Task<List<BalanceSheet>> GetByStockIdAsync(Guid stockId, int limit, List<string> periods, CancellationToken ct = default)
    {
        return await _context.BalanceSheets
            .Where(b => b.StockId == stockId && periods.Contains(b.Period))
            .OrderByDescending(b => b.Date)
            .Take(limit)
            .ToListAsync(ct);
    }
}
