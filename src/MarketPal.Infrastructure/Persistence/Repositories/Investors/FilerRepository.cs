using Gridify;
using Gridify.EntityFramework;
using MarketPal.Application.Common.Interfaces;
using MarketPal.Domain.Investors;
using Microsoft.EntityFrameworkCore;

namespace MarketPal.Infrastructure.Persistence.Repositories.Investors;

public class FilerRepository : RepositoryBase<Filer>, IFilerRepository
{
    private readonly AppDbContext _context;

    public FilerRepository(AppDbContext context) : base(context)
    {
        _context = context;
    }

    public async Task<Dictionary<string, Guid>> GetCikIdMapAsync(
        IReadOnlyCollection<string> ciks, CancellationToken ct = default)
    {
        if (ciks.Count == 0) return new Dictionary<string, Guid>();

        var rows = await _context.Filers
            .AsNoTracking()
            .Where(f => ciks.Contains(f.Cik))
            .Select(f => new { f.Cik, f.Id })
            .ToListAsync(ct);

        return rows.ToDictionary(r => r.Cik, r => r.Id);
    }

    public async Task<Dictionary<string, Filer>> GetTrackedByCiksAsync(
        IReadOnlyCollection<string> ciks, CancellationToken ct = default)
    {
        if (ciks.Count == 0) return new Dictionary<string, Filer>();

        var matches = await _context.Filers
            .Where(f => ciks.Contains(f.Cik))
            .ToListAsync(ct);

        return matches.ToDictionary(f => f.Cik);
    }

    public async Task<Dictionary<string, string>> GetNamesByCiksAsync(
        IReadOnlyCollection<string> ciks, CancellationToken ct = default)
    {
        if (ciks.Count == 0) return new Dictionary<string, string>();

        var rows = await _context.Filers
            .AsNoTracking()
            .Where(f => ciks.Contains(f.Cik) && f.Name != "")
            .Select(f => new { f.Cik, f.Name })
            .ToListAsync(ct);

        // A CIK can appear once in the filer list; first-wins guards against any dupes.
        return rows
            .GroupBy(r => r.Cik)
            .ToDictionary(g => g.Key, g => g.First().Name);
    }

    public async Task<Filer?> GetTrackedByCikAsync(string cik, CancellationToken ct = default)
    {
        return await _context.Filers
            .SingleOrDefaultAsync(f => f.Cik == cik, ct);
    }

    public async Task<Dictionary<string, Guid>> GetActiveCikIdMapAsync(CancellationToken ct = default)
    {
        var rows = await _context.Filers
            .AsNoTracking()
            .Where(f => f.IsActive)
            .Select(f => new { f.Cik, f.Id })
            .ToListAsync(ct);

        return rows.ToDictionary(r => r.Cik, r => r.Id);
    }

    public async Task<Dictionary<string, Guid>> GetFeaturedCikIdMapAsync(CancellationToken ct = default)
    {
        var rows = await _context.Filers
            .AsNoTracking()
            .Where(f => f.IsActive && f.IsFeatured)
            .Select(f => new { f.Cik, f.Id })
            .ToListAsync(ct);

        return rows.ToDictionary(r => r.Cik, r => r.Id);
    }

    public async Task<List<string>> GetAllSlugsAsync(CancellationToken ct = default)
    {
        return await _context.Filers
            .AsNoTracking()
            .Select(f => f.Slug)
            .ToListAsync(ct);
    }

    public async Task<Filer?> GetBySlugWithPerformanceAsync(string slug, CancellationToken ct = default)
    {
        return await _context.Filers
            .AsNoTracking()
            .Include(f => f.Performance)
            .SingleOrDefaultAsync(f => f.Slug == slug && f.IsActive, ct);
    }

    public async Task<(List<Filer> Items, int Total)> GetListAsync(
        bool featuredOnly,
        bool trackedOnly,
        GridifyQuery query,
        IGridifyMapper<Filer> mapper,
        CancellationToken ct = default)
    {
        var baseQuery = _context.Filers
            .AsNoTracking()
            .Include(f => f.Performance)
            .Where(f => f.IsActive);

        if (trackedOnly)
            // Everyone we've synced performance for (featured + previously-featured) — the
            // track-record scatter's universe. Unsynced universe filers have no Performance row.
            baseQuery = baseQuery.Where(f => f.Performance != null);
        else if (featuredOnly)
            baseQuery = baseQuery.Where(f => f.IsFeatured);

        if (string.IsNullOrWhiteSpace(query.OrderBy))
            query.OrderBy = "aum desc";

        var paging = await baseQuery.GridifyAsync(query, ct, mapper);
        return (paging.Data.ToList(), paging.Count);
    }
}
