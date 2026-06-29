using MarketPal.Application.Common.Interfaces;
using MarketPal.Domain.Investors;
using Microsoft.EntityFrameworkCore;

namespace MarketPal.Infrastructure.Persistence.Repositories.Investors;

public class FilerSectorRepository : RepositoryBase<FilerSector>, IFilerSectorRepository
{
    private readonly AppDbContext _context;

    public FilerSectorRepository(AppDbContext context) : base(context)
    {
        _context = context;
    }

    public async Task<Dictionary<string, (Guid Id, DateTime CreatedAt)>> GetExistingKeyMapAsync(
        Guid filerId, int year, int quarter, CancellationToken ct = default)
    {
        var rows = await _context.FilerSectors
            .AsNoTracking()
            .Where(s => s.FilerId == filerId && s.Year == year && s.Quarter == quarter)
            .Select(s => new { s.IndustryTitle, s.Id, s.CreatedAt })
            .ToListAsync(ct);

        return rows.ToDictionary(r => r.IndustryTitle, r => (r.Id, r.CreatedAt));
    }

    public async Task<List<FilerSector>> GetByFilerAndQuarterAsync(
        Guid filerId, int year, int quarter, CancellationToken ct = default)
    {
        return await _context.FilerSectors
            .AsNoTracking()
            .Where(s => s.FilerId == filerId && s.Year == year && s.Quarter == quarter)
            .OrderByDescending(s => s.Weight)
            .ToListAsync(ct);
    }
}
