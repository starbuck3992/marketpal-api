using Gridify;
using Gridify.EntityFramework;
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
        Guid filerId, int year, int quarter,
        GridifyQuery query,
        IGridifyMapper<FilerHolding> mapper,
        CancellationToken ct = default)
    {
        var baseQuery = _context.FilerHoldings
            .AsNoTracking()
            .Include(h => h.Stock!).ThenInclude(s => s!.Quote)
            .Where(h => h.FilerId == filerId && h.Year == year && h.Quarter == quarter);

        if (string.IsNullOrWhiteSpace(query.OrderBy))
            query.OrderBy = "valueUsd desc";

        var paging = await baseQuery.GridifyAsync(query, ct, mapper);
        return (paging.Data.ToList(), paging.Count);
    }

    public async Task<(List<FilerHolding> Items, int Total)> GetTransactionsAsync(
        Guid filerId,
        GridifyQuery query,
        IGridifyMapper<FilerHolding> mapper,
        CancellationToken ct = default)
    {
        // A "transaction" is any quarter in which the holding actually moved:
        // a buy/trim (SharesDelta != 0), a brand-new position, or a full exit.
        var baseQuery = _context.FilerHoldings
            .AsNoTracking()
            .Include(h => h.Stock)
            .Where(h => h.FilerId == filerId
                && ((h.SharesDelta != null && h.SharesDelta != 0m)
                    || h.IsNew == true
                    || h.IsSoldOut == true));

        if (string.IsNullOrWhiteSpace(query.OrderBy))
            query.OrderBy = "year desc,quarter desc,valueUsd desc";

        var paging = await baseQuery.GridifyAsync(query, ct, mapper);
        return (paging.Data.ToList(), paging.Count);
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

    public async Task<List<FilerHolding>> GetByFilerAndTickerAsync(
        Guid filerId, string ticker, CancellationToken ct = default)
    {
        return await _context.FilerHoldings
            .AsNoTracking()
            .Include(h => h.Stock!).ThenInclude(s => s.Quote)
            .Where(h => h.FilerId == filerId
                && (h.Symbol == ticker || (h.Stock != null && h.Stock.Ticker == ticker)))
            .OrderByDescending(h => h.Year)
            .ThenByDescending(h => h.Quarter)
            .ToListAsync(ct);
    }

    public async Task<List<FilerHolding>> GetByFilerAndCusipAsync(
        Guid filerId, string cusip, CancellationToken ct = default)
    {
        return await _context.FilerHoldings
            .AsNoTracking()
            .Include(h => h.Stock!).ThenInclude(s => s.Quote)
            .Where(h => h.FilerId == filerId && h.Cusip == cusip)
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
            // Featured-only to stay consistent with the ownership-history aggregate —
            // both feed the same stock Investors tab and must count the same filer set.
            .Where(h => h.Filer!.IsActive && h.Filer.IsFeatured && (h.IsSoldOut == null || !h.IsSoldOut.Value));

        query = stockId.HasValue
            ? query.Where(h => h.StockId == stockId.Value || h.Symbol == ticker)
            : query.Where(h => h.Symbol == ticker);

        return await query
            .OrderByDescending(h => h.ValueUsd)
            .ToListAsync(ct);
    }

    public async Task<List<(int Year, int Quarter, int HoldersCount, decimal TotalShares, decimal TotalValueUsd)>> GetOwnershipHistoryAsync(
        Guid? stockId, string ticker, CancellationToken ct = default)
    {
        var query = _context.FilerHoldings
            .AsNoTracking()
            .Where(h => h.Filer!.IsActive && h.Filer.IsFeatured)
            .Where(h => h.IsSoldOut == null || !h.IsSoldOut.Value);

        query = stockId.HasValue
            ? query.Where(h => h.StockId == stockId.Value || h.Symbol == ticker)
            : query.Where(h => h.Symbol == ticker);

        var rows = await query
            .GroupBy(h => new { h.Year, h.Quarter })
            .Select(g => new
            {
                g.Key.Year,
                g.Key.Quarter,
                HoldersCount = g.Select(x => x.FilerId).Distinct().Count(),
                TotalShares = g.Sum(x => x.Shares),
                TotalValueUsd = g.Sum(x => x.ValueUsd)
            })
            .OrderBy(r => r.Year)
            .ThenBy(r => r.Quarter)
            .ToListAsync(ct);

        return rows
            .Select(r => (r.Year, r.Quarter, r.HoldersCount, r.TotalShares, r.TotalValueUsd))
            .ToList();
    }

    public async Task<List<(Guid FilerId, int Year, int Quarter, decimal TotalValueUsd)>> GetQuarterValueSumsAsync(
        IReadOnlyCollection<Guid> filerIds, CancellationToken ct = default)
    {
        var rows = await _context.FilerHoldings
            .AsNoTracking()
            .Where(h => filerIds.Contains(h.FilerId)
                && (h.IsSoldOut == null || !h.IsSoldOut.Value))
            .GroupBy(h => new { h.FilerId, h.Year, h.Quarter })
            .Select(g => new
            {
                g.Key.FilerId,
                g.Key.Year,
                g.Key.Quarter,
                TotalValueUsd = g.Sum(x => x.ValueUsd)
            })
            .ToListAsync(ct);

        return rows
            .Select(r => (r.FilerId, r.Year, r.Quarter, r.TotalValueUsd))
            .ToList();
    }

    public async Task<List<FilerTopPositionRow>> GetTopPositionsAsync(
        IReadOnlyCollection<Guid> filerIds, int topN, CancellationToken ct = default)
    {
        if (filerIds.Count == 0) return [];

        // Raw SQL because EF can't express DISTINCT ON / LATERAL. The old LINQ form built a
        // correlated `Year*10+Quarter == (SELECT MAX(...))` per row — the arithmetic defeated
        // the (FilerId, Year, Quarter) index, so it scanned each filer's ENTIRE history
        // (~40s for the featured page). This grabs each filer's latest quarter off the index
        // via DISTINCT ON, then a LATERAL top-N — ~12x faster.
        const string sql = """
            WITH latest AS (
                SELECT DISTINCT ON (h."FilerId") h."FilerId", h."Year", h."Quarter"
                FROM investors.holdings h
                WHERE h."FilerId" = ANY({0})
                ORDER BY h."FilerId", h."Year" DESC, h."Quarter" DESC
            )
            SELECT top."FilerId", top."Ticker", top."NameOfIssuer", top."LogoUrl", top."WeightPct"
            FROM latest l
            CROSS JOIN LATERAL (
                SELECT l."FilerId"                        AS "FilerId",
                       COALESCE(s."Ticker", h."Symbol")   AS "Ticker",
                       h."NameOfIssuer"                    AS "NameOfIssuer",
                       s."LogoUrl"                         AS "LogoUrl",
                       h."WeightPct"                       AS "WeightPct"
                FROM investors.holdings h
                LEFT JOIN market.stocks s ON s."Id" = h."StockId"
                WHERE h."FilerId" = l."FilerId" AND h."Year" = l."Year" AND h."Quarter" = l."Quarter"
                  AND (h."IsSoldOut" IS NULL OR NOT h."IsSoldOut")
                  AND (s."Ticker" IS NOT NULL OR h."Symbol" IS NOT NULL)
                ORDER BY h."WeightPct" DESC
                LIMIT {1}
            ) top
            """;

        return await _context.Database
            .SqlQueryRaw<FilerTopPositionRow>(sql, filerIds.ToArray(), topN)
            .ToListAsync(ct);
    }

    public async Task<List<string>> GetDistinctSymbolsForQuarterAsync(
        int year, int quarter, CancellationToken ct = default)
    {
        // Most-held-by-value first, so a MaxSymbols-capped pre-warm covers the
        // stocks users are most likely to open instead of an alphabetical prefix.
        return await _context.FilerHoldings
            .AsNoTracking()
            .Where(h => h.Year == year && h.Quarter == quarter
                && h.Filer!.IsActive && h.Filer.IsFeatured
                && (h.IsSoldOut == null || !h.IsSoldOut.Value)
                && h.Symbol != null)
            .GroupBy(h => h.Symbol!)
            .OrderByDescending(g => g.Sum(x => x.ValueUsd))
            .Select(g => g.Key)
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
