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

    public async Task<Dictionary<(Guid StockId, int FiscalYear, string Period), (Guid Id, DateTime CreatedAt, string? Hash)>>
        GetExistingKeysWithHashAsync(List<Guid> stockIds, int year, List<string> periods, CancellationToken ct = default)
    {
        var rows = await _context.BalanceSheets
            .AsNoTracking()
            .Where(b => stockIds.Contains(b.StockId) && b.FiscalYear == year && periods.Contains(b.Period))
            .Select(b => new { b.Id, b.StockId, b.FiscalYear, b.Period, b.CreatedAt, b.Hash })
            .ToListAsync(ct);

        return rows.ToDictionary(
            r => (r.StockId, r.FiscalYear, r.Period),
            r => (r.Id, r.CreatedAt, r.Hash));
    }

    public async Task<List<BalanceSheet>> GetByStockIdAsync(Guid stockId, int fiscalYearFrom, List<string> periods, CancellationToken ct = default)
    {
        return await _context.BalanceSheets
            .Where(b => b.StockId == stockId && periods.Contains(b.Period) && b.FiscalYear >= fiscalYearFrom)
            .OrderByDescending(b => b.Date)
            .ToListAsync(ct);
    }
}
