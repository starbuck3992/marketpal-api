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

    public async Task<(List<FilerHolding> Items, int Total)> GetSnapshotAsync(
        Guid filerId, int year, int quarter, string type, string sort, int skip, int take,
        CancellationToken ct = default)
    {
        var query = _context.FilerHoldings
            .AsNoTracking()
            .Where(h => h.FilerId == filerId && h.Year == year && h.Quarter == quarter);

        query = type switch
        {
            "options" => query.Where(h => h.PutCallShare == "PUT" || h.PutCallShare == "CALL"),
            "all" => query,
            _ => query.Where(h => h.PutCallShare == "COMMON")
        };

        var total = await query.CountAsync(ct);

        query = sort switch
        {
            "latest-trades" => query.OrderByDescending(h => Math.Abs(h.SharesDelta ?? 0m)),
            "new" => query.OrderByDescending(h => h.IsNew == true ? 1 : 0).ThenByDescending(h => h.ValueUsd),
            _ => query.OrderByDescending(h => h.ValueUsd)
        };

        var items = await query.Skip(skip).Take(take).ToListAsync(ct);
        return (items, total);
    }

    public async Task<List<(int Year, int Quarter)>> GetAvailableQuartersAsync(
        Guid filerId, CancellationToken ct = default)
    {
        var rows = await _context.FilerHoldings
            .AsNoTracking()
            .Where(h => h.FilerId == filerId)
            .Select(h => new { h.Year, h.Quarter })
            .Distinct()
            .OrderByDescending(h => h.Year)
            .ThenByDescending(h => h.Quarter)
            .ToListAsync(ct);

        return rows.Select(r => (r.Year, r.Quarter)).ToList();
    }

    public async Task<(int Year, int Quarter)?> GetLatestQuarterForFilerAsync(
        Guid filerId, CancellationToken ct = default)
    {
        var row = await _context.FilerHoldings
            .AsNoTracking()
            .Where(h => h.FilerId == filerId)
            .OrderByDescending(h => h.Year)
            .ThenByDescending(h => h.Quarter)
            .Select(h => new { h.Year, h.Quarter })
            .FirstOrDefaultAsync(ct);

        return row is null ? null : (row.Year, row.Quarter);
    }

    public async Task<(int Year, int Quarter, int CommonCount, int OptionsCount)?> GetLatestQuarterStatsAsync(
        Guid filerId, CancellationToken ct = default)
    {
        var row = await _context.FilerHoldings
            .AsNoTracking()
            .Where(h => h.FilerId == filerId)
            .GroupBy(h => new { h.Year, h.Quarter })
            .Select(g => new
            {
                g.Key.Year,
                g.Key.Quarter,
                CommonCount = g.Count(h => h.PutCallShare == "COMMON"),
                OptionsCount = g.Count(h => h.PutCallShare == "PUT" || h.PutCallShare == "CALL")
            })
            .OrderByDescending(s => s.Year)
            .ThenByDescending(s => s.Quarter)
            .FirstOrDefaultAsync(ct);

        return row is null ? null : (row.Year, row.Quarter, row.CommonCount, row.OptionsCount);
    }

    public async Task<(int Year, int Quarter)?> GetGloballyLatestQuarterAsync(CancellationToken ct = default)
    {
        var row = await _context.FilerHoldings
            .AsNoTracking()
            .Where(h => h.Filer!.IsActive && h.Filer.IsFeatured)
            .OrderByDescending(h => h.Year)
            .ThenByDescending(h => h.Quarter)
            .Select(h => new { h.Year, h.Quarter })
            .FirstOrDefaultAsync(ct);

        return row is null ? null : (row.Year, row.Quarter);
    }

    public async Task<List<FilerHolding>> GetByFilerAndStockAsync(
        Guid filerId, Guid stockId, CancellationToken ct = default)
    {
        return await _context.FilerHoldings
            .AsNoTracking()
            .Where(h => h.FilerId == filerId && h.StockId == stockId)
            .OrderByDescending(h => h.Year)
            .ThenByDescending(h => h.Quarter)
            .ToListAsync(ct);
    }

    public async Task<List<FilerHolding>> GetForStockAsync(
        Guid? stockId, string ticker, int year, int quarter, CancellationToken ct = default)
    {
        var query = _context.FilerHoldings
            .AsNoTracking()
            .Include(h => h.Filer)
            .Where(h => h.Year == year && h.Quarter == quarter)
            .Where(h => h.Filer!.IsActive && (h.IsSoldOut == null || !h.IsSoldOut.Value));

        query = stockId.HasValue
            ? query.Where(h => h.StockId == stockId.Value || h.Symbol == ticker)
            : query.Where(h => h.Symbol == ticker);

        return await query
            .OrderByDescending(h => h.ValueUsd)
            .ToListAsync(ct);
    }

    public async Task<int> CountByFilerAndTypeAsync(
        Guid filerId, int year, int quarter, string type, CancellationToken ct = default)
    {
        var query = _context.FilerHoldings
            .AsNoTracking()
            .Where(h => h.FilerId == filerId && h.Year == year && h.Quarter == quarter);

        query = type switch
        {
            "options" => query.Where(h => h.PutCallShare == "PUT" || h.PutCallShare == "CALL"),
            "all" => query,
            _ => query.Where(h => h.PutCallShare == "COMMON")
        };

        return await query.CountAsync(ct);
    }
}
