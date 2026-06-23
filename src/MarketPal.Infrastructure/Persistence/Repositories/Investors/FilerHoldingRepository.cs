using MarketPal.Application.Common.Interfaces;
using MarketPal.Domain.Investors;
using Microsoft.EntityFrameworkCore;

namespace MarketPal.Infrastructure.Persistence.Repositories.Investors;

public class FilerHoldingRepository : RepositoryBase<FilerHolding>, IFilerHoldingRepository
{
    private readonly AppDbContext _context;

    public FilerHoldingRepository(AppDbContext context) : base(context)
    {
        _context = context;
    }

    public async Task<Dictionary<(string Cusip, string PutCallShare), (Guid Id, DateTime CreatedAt)>> GetExistingKeyMapAsync(
        Guid filerId, int year, int quarter, CancellationToken ct = default)
    {
        var rows = await _context.FilerHoldings
            .AsNoTracking()
            .Where(h => h.FilerId == filerId && h.Year == year && h.Quarter == quarter)
            .Select(h => new { h.Cusip, h.PutCallShare, h.Id, h.CreatedAt })
            .ToListAsync(ct);

        return rows.ToDictionary(
            r => (r.Cusip, r.PutCallShare),
            r => (r.Id, r.CreatedAt));
    }

    public async Task<int> MarkMissingAsSoldOutAsync(
        Guid filerId, int year, int quarter,
        IReadOnlyCollection<(string Cusip, string PutCallShare)> keptKeys,
        CancellationToken ct = default)
    {
        var keptCusips = keptKeys.Select(k => k.Cusip).Distinct().ToList();
        var keptComposite = keptKeys.Select(k => k.Cusip + "|" + k.PutCallShare).ToHashSet();

        var candidates = await _context.FilerHoldings
            .Where(h => h.FilerId == filerId
                && h.Year == year
                && h.Quarter == quarter
                && !keptCusips.Contains(h.Cusip))
            .Select(h => new { h.Id, h.Cusip, h.PutCallShare })
            .ToListAsync(ct);

        var missingIds = candidates
            .Where(c => !keptComposite.Contains(c.Cusip + "|" + c.PutCallShare))
            .Select(c => c.Id)
            .ToList();

        if (missingIds.Count == 0) return 0;

        return await _context.FilerHoldings
            .Where(h => missingIds.Contains(h.Id))
            .ExecuteUpdateAsync(s => s
                .SetProperty(h => h.IsSoldOut, true)
                .SetProperty(h => h.Shares, 0m)
                .SetProperty(h => h.Action, "sold-out")
                .SetProperty(h => h.UpdatedAt, DateTime.UtcNow),
                ct);
    }
}
