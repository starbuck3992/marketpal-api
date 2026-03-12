using MarketPal.Application.Common.Interfaces;
using MarketPal.Domain.Financials;
using Microsoft.EntityFrameworkCore;

namespace MarketPal.Infrastructure.Persistence.Repositories;

public class RevenueGeographicSegmentationRepository : RepositoryBase<RevenueGeographicSegmentation>, IRevenueGeographicSegmentationRepository
{
    private readonly AppDbContext _context;

    public RevenueGeographicSegmentationRepository(AppDbContext context) : base(context)
    {
        _context = context;
    }

    public async Task<List<RevenueGeographicSegmentation>> GetByStockIdAndPeriodsAsync(
        Guid stockId, List<string> periods, CancellationToken ct = default)
    {
        return await _context.RevenueGeographicSegmentations
            .Where(r => r.StockId == stockId && periods.Contains(r.Period))
            .ToListAsync(ct);
    }

    public async Task<List<RevenueGeographicSegmentation>> GetByStockIdAsync(
        Guid stockId, int limit, List<string> periods, CancellationToken ct = default)
    {
        var latestPeriods = await _context.RevenueGeographicSegmentations
            .Where(r => r.StockId == stockId && periods.Contains(r.Period))
            .Select(r => new { r.Date, r.Period, r.FiscalYear })
            .Distinct()
            .OrderByDescending(r => r.Date)
            .Take(limit)
            .ToListAsync(ct);

        if (latestPeriods.Count == 0) return [];

        var dates = latestPeriods.Select(p => p.Date).ToHashSet();

        return await _context.RevenueGeographicSegmentations
            .Where(r => r.StockId == stockId && dates.Contains(r.Date) && periods.Contains(r.Period))
            .OrderByDescending(r => r.Date)
            .ThenBy(r => r.SegmentName)
            .ToListAsync(ct);
    }
}
