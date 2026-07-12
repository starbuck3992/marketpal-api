using MarketPal.Application.Common.Interfaces;
using MarketPal.Domain.Investors;
using Microsoft.EntityFrameworkCore;

namespace MarketPal.Infrastructure.Persistence.Repositories.Investors;

public class FilerPerformancePointRepository : RepositoryBase<FilerPerformancePoint>, IFilerPerformancePointRepository
{
    private readonly AppDbContext _context;

    public FilerPerformancePointRepository(AppDbContext context) : base(context)
    {
        _context = context;
    }

    public async Task<List<FilerPerformancePoint>> GetByFilerIdAsync(Guid filerId, CancellationToken ct = default)
    {
        return await _context.FilerPerformancePoints
            .AsNoTracking()
            .Where(p => p.FilerId == filerId)
            .OrderBy(p => p.Year)
            .ThenBy(p => p.Quarter)
            .ToListAsync(ct);
    }

    public async Task<List<FilerPerformancePoint>> GetForAggregateFilersAsync(CancellationToken ct = default)
    {
        // The "our investors" aggregate covers ALL active tracked filers we've synced —
        // not just the starred/featured list. Previously-featured filers (IsFeatured=false
        // but still IsActive, data intact) stay in the index; only IsActive=false drops out.
        // Only synced filers have performance points, so IsActive alone = the curated set.
        return await _context.FilerPerformancePoints
            .AsNoTracking()
            .Where(p => p.Filer!.IsActive)
            .OrderBy(p => p.Year)
            .ThenBy(p => p.Quarter)
            .ToListAsync(ct);
    }

    public async Task<Dictionary<Guid, (int MinIndex, int MaxIndex)>> GetQuarterRangeByFilerIdsAsync(
        IReadOnlyCollection<Guid> filerIds, CancellationToken ct = default)
    {
        var rows = await _context.FilerPerformancePoints
            .AsNoTracking()
            .Where(p => filerIds.Contains(p.FilerId))
            .GroupBy(p => p.FilerId)
            .Select(g => new
            {
                FilerId = g.Key,
                MinIndex = g.Min(x => x.Year * 4 + x.Quarter),
                MaxIndex = g.Max(x => x.Year * 4 + x.Quarter),
            })
            .ToListAsync(ct);

        return rows.ToDictionary(r => r.FilerId, r => (r.MinIndex, r.MaxIndex));
    }
}
