using MarketPal.Application.Common.Interfaces;
using MarketPal.Domain.Financials;
using Microsoft.EntityFrameworkCore;

namespace MarketPal.Infrastructure.Persistence.Repositories;

public class AnalystEstimateRepository : RepositoryBase<AnalystEstimate>, IAnalystEstimateRepository
{
    private readonly AppDbContext _context;

    public AnalystEstimateRepository(AppDbContext context) : base(context)
    {
        _context = context;
    }

    public async Task<List<AnalystEstimate>> GetByStockIdAndPeriodsAsync(
        Guid stockId, List<string> periods, CancellationToken ct = default)
    {
        return await _context.AnalystEstimates
            .Where(e => e.StockId == stockId && periods.Contains(e.Period))
            .ToListAsync(ct);
    }

    public async Task<List<AnalystEstimate>> GetByStockIdAsync(
        Guid stockId, int fiscalYearFrom, List<string> periods, CancellationToken ct = default)
    {
        return await _context.AnalystEstimates
            .Where(e => e.StockId == stockId && periods.Contains(e.Period) && e.FiscalYear >= fiscalYearFrom)
            .OrderByDescending(e => e.Date)
            .ToListAsync(ct);
    }
}
