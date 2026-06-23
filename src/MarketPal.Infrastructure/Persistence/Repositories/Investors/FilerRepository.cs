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
        bool featuredOnly, string sort, int skip, int take, CancellationToken ct = default)
    {
        var query = _context.Filers
            .AsNoTracking()
            .Include(f => f.Performance)
            .Where(f => f.IsActive);

        if (featuredOnly)
            query = query.Where(f => f.IsFeatured);

        var total = await query.CountAsync(ct);

        query = sort switch
        {
            "name" => query.OrderBy(f => f.Name),
            "perf1y" => query
                .OrderBy(f => f.Performance == null || f.Performance.Performance1Year == null ? 1 : 0)
                .ThenByDescending(f => f.Performance != null ? f.Performance.Performance1Year : null),
            _ => query
                .OrderBy(f => f.AssetsUnderManagement == null ? 1 : 0)
                .ThenByDescending(f => f.AssetsUnderManagement)
        };

        var items = await query.Skip(skip).Take(take).ToListAsync(ct);
        return (items, total);
    }
}
