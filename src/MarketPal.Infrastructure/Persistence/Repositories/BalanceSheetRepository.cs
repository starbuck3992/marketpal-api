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

    public async Task<List<BalanceSheet>> GetByStockIdsAndPeriodAsync(
        List<Guid> stockIds, int year, string period, CancellationToken ct = default)
    {
        return await _context.BalanceSheets
            .Where(b => stockIds.Contains(b.StockId) && b.FiscalYear == year && b.Period == period)
            .ToListAsync(ct);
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
