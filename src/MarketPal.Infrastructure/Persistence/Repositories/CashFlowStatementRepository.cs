using MarketPal.Application.Common.Interfaces;
using MarketPal.Domain.Financials;
using Microsoft.EntityFrameworkCore;

namespace MarketPal.Infrastructure.Persistence.Repositories;

public class CashFlowStatementRepository : RepositoryBase<CashFlowStatement>, ICashFlowStatementRepository
{
    private readonly AppDbContext _context;

    public CashFlowStatementRepository(AppDbContext context) : base(context)
    {
        _context = context;
    }

    public async Task<List<CashFlowStatement>> GetByStockIdsAndPeriodsAsync(
        List<Guid> stockIds, int year, List<string> periods, CancellationToken ct = default)
    {
        return await _context.CashFlowStatements
            .Where(c => stockIds.Contains(c.StockId) && c.FiscalYear == year && periods.Contains(c.Period))
            .ToListAsync(ct);
    }

    public async Task<HashSet<(Guid StockId, int FiscalYear, string Period)>> GetExistingKeysAsync(
        List<Guid> stockIds, int year, List<string> periods, CancellationToken ct = default)
    {
        var keys = await _context.CashFlowStatements
            .AsNoTracking()
            .Where(c => stockIds.Contains(c.StockId) && c.FiscalYear == year && periods.Contains(c.Period))
            .Select(c => new { c.StockId, c.FiscalYear, c.Period })
            .ToListAsync(ct);
        return keys.Select(k => (k.StockId, k.FiscalYear, k.Period)).ToHashSet();
    }

    public async Task<List<CashFlowStatement>> GetByStockIdAsync(Guid stockId, int limit, List<string> periods, CancellationToken ct = default)
    {
        return await _context.CashFlowStatements
            .Where(c => c.StockId == stockId && periods.Contains(c.Period))
            .OrderByDescending(c => c.Date)
            .Take(limit)
            .ToListAsync(ct);
    }
}
