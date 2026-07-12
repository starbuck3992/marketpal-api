using MarketPal.Application.Common.Interfaces;
using MarketPal.Domain.Investors;
using Microsoft.EntityFrameworkCore;

namespace MarketPal.Infrastructure.Persistence.Repositories.Investors;

public class FilerFilingRepository : RepositoryBase<FilerFiling>, IFilerFilingRepository
{
    private readonly AppDbContext _context;

    public FilerFilingRepository(AppDbContext context) : base(context)
    {
        _context = context;
    }

    public async Task<List<FilerFiling>> GetByFilerIdsAsync(
        IReadOnlyCollection<Guid> filerIds, CancellationToken ct = default)
    {
        return await _context.FilerFilings
            .Where(f => filerIds.Contains(f.FilerId))
            .ToListAsync(ct);
    }

    public async Task<List<FilerFiling>> GetByFilerIdAsync(Guid filerId, CancellationToken ct = default)
    {
        return await _context.FilerFilings
            .Where(f => f.FilerId == filerId)
            .ToListAsync(ct);
    }

    public async Task<List<FilerFiling>> GetRecentAsync(int limit, CancellationToken ct = default)
    {
        return await _context.FilerFilings
            .AsNoTracking()
            .Include(f => f.Filer)
            .Where(f => f.Filer!.IsActive && f.Filer.IsFeatured)
            // Live-caught filings (real FilingDate) rank by date; backfilled rows
            // (null date, from the dates endpoint) fall to the bottom by quarter —
            // otherwise Postgres' NULLS-FIRST would float old backfill above fresh filings.
            .OrderBy(f => f.FilingDate == null)
            .ThenByDescending(f => f.FilingDate)
            .ThenByDescending(f => f.Year)
            .ThenByDescending(f => f.Quarter)
            .Take(limit)
            .ToListAsync(ct);
    }
}
