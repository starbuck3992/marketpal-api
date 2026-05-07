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
        Guid stockId, int fiscalYearFrom, List<string> periods, CancellationToken ct = default)
    {
        return await _context.RevenueGeographicSegmentations
            .Where(r => r.StockId == stockId && periods.Contains(r.Period) && r.FiscalYear >= fiscalYearFrom)
            .OrderByDescending(r => r.Date)
            .ThenBy(r => r.SegmentName)
            .ToListAsync(ct);
    }
}
