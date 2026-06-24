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

    public async Task<List<IncomeStatement>> GetByStockIdsAndPeriodsAsync(
        List<Guid> stockIds, int year, List<string> periods, CancellationToken ct = default)
    {
        return await _context.IncomeStatements
            .Where(i => stockIds.Contains(i.StockId) && i.FiscalYear == year && periods.Contains(i.Period))
            .ToListAsync(ct);
    }

    public async Task<Dictionary<(Guid StockId, int FiscalYear, string Period), (Guid Id, DateTime CreatedAt, string? Hash)>>
        GetExistingKeysWithHashAsync(List<Guid> stockIds, int year, List<string> periods, CancellationToken ct = default)
    {
        var rows = await _context.IncomeStatements
            .AsNoTracking()
            .Where(i => stockIds.Contains(i.StockId) && i.FiscalYear == year && periods.Contains(i.Period))
            .Select(i => new { i.Id, i.StockId, i.FiscalYear, i.Period, i.CreatedAt, i.Hash })
            .ToListAsync(ct);

        return rows.ToDictionary(
            r => (r.StockId, r.FiscalYear, r.Period),
            r => (r.Id, r.CreatedAt, r.Hash));
    }

    public async Task<List<IncomeStatement>> GetByStockIdAsync(Guid stockId, int fiscalYearFrom, List<string> periods, CancellationToken ct = default)
    {
        return await _context.IncomeStatements
            .Where(i => i.StockId == stockId && periods.Contains(i.Period) && i.FiscalYear >= fiscalYearFrom)
            .OrderByDescending(i => i.Date)
            .ToListAsync(ct);
    }

    private static readonly string[] QuarterlyPeriods = ["Q1", "Q2", "Q3", "Q4"];

    public async Task<List<IncomeStatementPeriodMatch>> GetQuarterlyMatchesByValueAsync(
        List<Guid> stockIds, List<decimal> revenues, CancellationToken ct = default)
    {
        if (stockIds.Count == 0 || revenues.Count == 0) return [];

        // Scoped to the requested stocks + revenue values → a small candidate set the caller
        // disambiguates in memory on the full (StockId, Revenue, EpsDiluted) tuple. Revenue (24,2)
        // and EpsDiluted (18,6) match the earnings RevenueActual/EpsActual scales, so equality is exact.
        return await _context.IncomeStatements
            .AsNoTracking()
            .Where(i => stockIds.Contains(i.StockId)
                        && QuarterlyPeriods.Contains(i.Period)
                        && revenues.Contains(i.Revenue))
            .Select(i => new IncomeStatementPeriodMatch(
                i.StockId, i.Revenue, i.EpsDiluted, i.FiscalYear, i.Period))
            .ToListAsync(ct);
    }
}
