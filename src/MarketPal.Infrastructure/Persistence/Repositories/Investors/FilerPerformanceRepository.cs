using MarketPal.Application.Common.Interfaces;
using MarketPal.Domain.Investors;
using Microsoft.EntityFrameworkCore;

namespace MarketPal.Infrastructure.Persistence.Repositories.Investors;

public class FilerPerformanceRepository : RepositoryBase<FilerPerformance>, IFilerPerformanceRepository
{
    private readonly AppDbContext _context;

    public FilerPerformanceRepository(AppDbContext context) : base(context)
    {
        _context = context;
    }

    public async Task<FilerPerformance?> GetTrackedByFilerIdAsync(
        Guid filerId, CancellationToken ct = default)
    {
        return await _context.FilerPerformances
            .SingleOrDefaultAsync(p => p.FilerId == filerId, ct);
    }

    public async Task<FilerPerformance?> GetByFilerIdAsync(
        Guid filerId, CancellationToken ct = default)
    {
        return await _context.FilerPerformances
            .AsNoTracking()
            .SingleOrDefaultAsync(p => p.FilerId == filerId, ct);
    }

    public async Task<List<FilerPerformance>> GetForAggregateFilersAsync(CancellationToken ct = default)
    {
        // Same universe as the aggregate series — all active tracked filers we've synced,
        // including previously-featured ones (IsFeatured=false). See point repo for why.
        return await _context.FilerPerformances
            .AsNoTracking()
            .Where(p => p.Filer!.IsActive)
            .ToListAsync(ct);
    }
}
