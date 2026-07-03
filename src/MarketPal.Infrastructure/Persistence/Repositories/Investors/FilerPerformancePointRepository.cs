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

    public async Task<List<FilerPerformancePoint>> GetForFeaturedFilersAsync(CancellationToken ct = default)
    {
        return await _context.FilerPerformancePoints
            .AsNoTracking()
            .Where(p => p.Filer!.IsActive && p.Filer.IsFeatured)
            .OrderBy(p => p.Year)
            .ThenBy(p => p.Quarter)
            .ToListAsync(ct);
    }
}
