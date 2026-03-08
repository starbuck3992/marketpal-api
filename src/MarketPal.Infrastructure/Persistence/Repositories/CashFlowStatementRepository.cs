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

    public async Task<List<CashFlowStatement>> GetByStockIdsAndPeriodAsync(
        List<Guid> stockIds, int year, string period, CancellationToken ct = default)
    {
        return await _context.CashFlowStatements
            .Where(c => stockIds.Contains(c.StockId) && c.FiscalYear == year && c.Period == period)
            .ToListAsync(ct);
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
