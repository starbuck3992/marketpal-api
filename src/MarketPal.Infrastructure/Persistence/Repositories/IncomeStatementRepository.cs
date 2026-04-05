using MarketPal.Application.Common.Interfaces;
using MarketPal.Domain.Financials;
using Microsoft.EntityFrameworkCore;

namespace MarketPal.Infrastructure.Persistence.Repositories;

public class IncomeStatementRepository : RepositoryBase<IncomeStatement>, IIncomeStatementRepository
{
    private readonly AppDbContext _context;
    
    public IncomeStatementRepository(AppDbContext context) : base(context)
    {
        _context = context;
    }

    public async Task<List<IncomeStatement>> GetByStockIdsAndPeriodsAsync(List<Guid> stockIds, int year, List<string> periods, CancellationToken ct = default)
    {
        return await _context.IncomeStatements
            .Where(i => stockIds.Contains(i.StockId) && i.FiscalYear == year && periods.Contains(i.Period))
            .ToListAsync(ct);
    }

    public async Task<HashSet<(Guid StockId, int FiscalYear, string Period)>> GetExistingKeysAsync(
        List<Guid> stockIds, int year, List<string> periods, CancellationToken ct = default)
    {
        var keys = await _context.IncomeStatements
            .AsNoTracking()
            .Where(i => stockIds.Contains(i.StockId) && i.FiscalYear == year && periods.Contains(i.Period))
            .Select(i => new { i.StockId, i.FiscalYear, i.Period })
            .ToListAsync(ct);
        return keys.Select(k => (k.StockId, k.FiscalYear, k.Period)).ToHashSet();
    }

    public async Task<List<IncomeStatement>> GetByStockIdAsync(Guid stockId, int limit, List<string> periods, CancellationToken ct = default)
    {
        return await _context.IncomeStatements
            .Where(i => i.StockId == stockId && periods.Contains(i.Period))
            .OrderByDescending(i => i.Date)
            .Take(limit)
            .ToListAsync(ct);
    }
}