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

    public async Task<Dictionary<(Guid StockId, int FiscalYear, string Period), (Guid Id, DateTime CreatedAt, string? Hash)>>
        GetExistingKeysWithHashAsync(List<Guid> stockIds, int year, List<string> periods, CancellationToken ct = default)
    {
        var rows = await _context.CashFlowStatements
            .AsNoTracking()
            .Where(c => stockIds.Contains(c.StockId) && c.FiscalYear == year && periods.Contains(c.Period))
            .Select(c => new { c.Id, c.StockId, c.FiscalYear, c.Period, c.CreatedAt, c.Hash })
            .ToListAsync(ct);

        return rows.ToDictionary(
            r => (r.StockId, r.FiscalYear, r.Period),
            r => (r.Id, r.CreatedAt, r.Hash));
    }

    public async Task<List<CashFlowStatement>> GetByStockIdAsync(Guid stockId, int fiscalYearFrom, List<string> periods, CancellationToken ct = default)
    {
        return await _context.CashFlowStatements
            .Where(c => c.StockId == stockId && periods.Contains(c.Period) && c.FiscalYear >= fiscalYearFrom)
            .OrderByDescending(c => c.Date)
            .ToListAsync(ct);
    }
}
