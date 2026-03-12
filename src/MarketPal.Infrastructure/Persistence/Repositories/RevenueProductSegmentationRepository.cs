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
        Guid stockId, int limit, List<string> periods, CancellationToken ct = default)
    {
        // Get the latest N distinct (Date, Period, FiscalYear) combos, then fetch all segments for those
        var latestPeriods = await _context.RevenueProductSegmentations
            .Where(r => r.StockId == stockId && periods.Contains(r.Period))
            .Select(r => new { r.Date, r.Period, r.FiscalYear })
            .Distinct()
            .OrderByDescending(r => r.Date)
            .Take(limit)
            .ToListAsync(ct);

        if (latestPeriods.Count == 0) return [];

        var dates = latestPeriods.Select(p => p.Date).ToHashSet();

        return await _context.RevenueProductSegmentations
            .Where(r => r.StockId == stockId && dates.Contains(r.Date) && periods.Contains(r.Period))
            .OrderByDescending(r => r.Date)
            .ThenBy(r => r.SegmentName)
            .ToListAsync(ct);
    }
}
