using MarketPal.Application.Common.Interfaces;
using MarketPal.Domain.Financials;
using Microsoft.EntityFrameworkCore;

namespace MarketPal.Infrastructure.Persistence.Repositories;

public class RevenueProductSegmentationRepository : RepositoryBase<RevenueProductSegmentation>, IRevenueProductSegmentationRepository
{
    private readonly AppDbContext _context;
    
    public RevenueProductSegmentationRepository(AppDbContext context) : base(context)
    {
        _context = context;
    }
    
    public async Task<List<RevenueProductSegmentation>> GetByStockIdAndPeriodsAsync(
        Guid stockId, List<string> periods, CancellationToken ct = default)
    {
        return await _context.RevenueProductSegmentations
            .Where(r => r.StockId == stockId && periods.Contains(r.Period))
            .ToListAsync(ct);
    }

    public async Task<List<RevenueProductSegmentation>> GetByStockIdAsync(
        Guid stockId, int fiscalYearFrom, List<string> periods, CancellationToken ct = default)
    {
        return await _context.RevenueProductSegmentations
            .Where(r => r.StockId == stockId && periods.Contains(r.Period) && r.FiscalYear >= fiscalYearFrom)
            .OrderByDescending(r => r.Date)
            .ThenBy(r => r.SegmentName)
            .ToListAsync(ct);
    }
}
