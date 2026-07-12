using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Common.Models;
using MarketPal.Domain.Market;
using Microsoft.EntityFrameworkCore;

namespace MarketPal.Infrastructure.Persistence.Repositories;

public class StockRepository : RepositoryBase<Stock>, IStockRepository
{
    private readonly AppDbContext _context;
    
    public StockRepository(AppDbContext context) : base(context)
    {
        _context = context;
    }


    public async Task<Stock?> GetByTickerAsync(string ticker, CancellationToken ct = default)
    {
        // Include Quote and Profile for convenience, as they are often needed together with Stock
        return await _context.Stocks.Include(s => s.Quote).Include(s => s.Profile).SingleOrDefaultAsync(s => s.Ticker.ToUpper() == ticker.ToUpper(), cancellationToken: ct);
    }

    public async Task<List<Stock>> GetByTickersAsync(IEnumerable<string> tickers, CancellationToken ct = default)
    {
        return await _context.Stocks.Where(s => tickers.Contains(s.Ticker)).ToListAsync(cancellationToken: ct);
    }

    public async Task<List<Stock>> GetSummaryByTickersAsync(IEnumerable<string> tickers, CancellationToken ct = default)
    {
        // Includes Quote only (no Profile) — feeds the lightweight multi-ticker summary endpoint.
        // Skipping Profile keeps the join cost down for watchlist-style list views.
        var upperTickers = tickers.Select(t => t.ToUpper()).ToList();
        return await _context.Stocks
            .Include(s => s.Quote)
            .Where(s => upperTickers.Contains(s.Ticker.ToUpper()))
            .ToListAsync(ct);
    }

    public Task<Dictionary<string, Guid>> GetTickerIdMapAsync(IEnumerable<string> tickers, CancellationToken ct = default)
        => GetTickerIdMapCoreAsync(tickers, null, ct);

    public Task<Dictionary<string, Guid>> GetTickerIdMapAsync(IEnumerable<string> tickers, AssetType assetType, CancellationToken ct = default)
        => GetTickerIdMapCoreAsync(tickers, assetType, ct);

    private async Task<Dictionary<string, Guid>> GetTickerIdMapCoreAsync(
        IEnumerable<string> tickers, AssetType? assetType, CancellationToken ct)
    {
        var query = _context.Stocks
            .AsNoTracking()
            .Where(s => tickers.Contains(s.Ticker));

        if (assetType is not null)
            query = query.Where(s => s.AssetType == assetType.Value);

        return await query
            .Select(s => new { s.Ticker, s.Id })
            .ToDictionaryAsync(s => s.Ticker.ToUpper(), s => s.Id, ct);
    }

    public async Task<Dictionary<string, Guid>> GetCusipIdMapAsync(IEnumerable<string> cusips, CancellationToken ct = default)
    {
        var rows = await _context.Stocks
            .AsNoTracking()
            .Where(s => s.Cusip != null && cusips.Contains(s.Cusip))
            .Select(s => new
            {
                Cusip = s.Cusip!,
                s.Id,
                s.Ticker,
                MarketCap = s.Quote != null ? s.Quote.MarketCap : (decimal?)null
            })
            .ToListAsync(ct);

        // Among the colliding stocks (all the SAME company — same CUSIP), a ticker that appears
        // as an OldSymbol in the rename history was renamed away, i.e. it's stale. Prefer the
        // current one (ZI+GTM → GTM, AADI+WHWK → WHWK). This is SAFE — it only breaks ties within
        // one company, so it can't cause a wrong-company link the way symbol-based *linking* did.
        var candidateTickers = rows.Select(r => r.Ticker).Distinct().ToList();
        var staleTickers = candidateTickers.Count == 0
            ? new HashSet<string>()
            : (await _context.SymbolChanges.AsNoTracking()
                .Where(sc => candidateTickers.Contains(sc.OldSymbol))
                .Select(sc => sc.OldSymbol)
                .ToListAsync(ct)).ToHashSet();

        // A CUSIP should be one security, but our stocks table has collisions (share classes,
        // renamed tickers, foreign listings, a few dirty rows). Pick DETERMINISTICALLY — never
        // GroupBy().First(), which returns an arbitrary row per run. Order:
        //   1. clean ticker (no '.') first — 13F holdings are the US security, so the clean US
        //      ticker (V) beats the foreign listing (V.BA / AAPL.NE / .L / .TO), which also
        //      carries garbage market data. This must come FIRST: a reused ticker (V, renamed
        //      away by Vivendi in 2006 but re-taken by Visa) is flagged stale below, so without
        //      this the foreign V.BA would wrongly win.
        //   2. current ticker (not renamed away) — ZI+GTM → GTM.
        //   3. largest market cap (primary listing, nulls last), then Ticker, then Id.
        return rows
            .GroupBy(r => r.Cusip)
            .ToDictionary(
                g => g.Key,
                g => g.OrderBy(r => r.Ticker.Contains('.') ? 1 : 0)
                      .ThenBy(r => staleTickers.Contains(r.Ticker) ? 1 : 0)
                      .ThenByDescending(r => r.MarketCap ?? decimal.MinValue)
                      .ThenBy(r => r.Ticker)
                      .ThenBy(r => r.Id)
                      .First().Id);
    }

    public async Task<Dictionary<Guid, StockSummary>> GetSummariesByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct = default)
    {
        if (ids.Count == 0) return new Dictionary<Guid, StockSummary>();

        var rows = await _context.Stocks
            .AsNoTracking()
            .Include(s => s.Quote)
            .Where(s => ids.Contains(s.Id))
            .Select(s => new StockSummary(
                s.Id,
                s.Ticker,
                s.Name,
                s.Sector,
                s.Industry,
                s.LogoUrl,
                s.Quote != null ? s.Quote.Price : null))
            .ToListAsync(ct);

        return rows.ToDictionary(r => r.Id);
    }

    public async Task<List<Stock>> SearchAsync(string query, CancellationToken ct = default)
    {
        var upperQuery = query.ToUpper();

        return await _context.Stocks
            .Where(s =>
                s.Ticker.Contains(upperQuery) ||
                EF.Functions.ILike(s.Name, $"%{query}%"))
            .Where(s => s.AssetType == AssetType.Stock)
            .OrderBy(s =>
                !s.Ticker.Contains(".") && s.Ticker.Contains(upperQuery) ? 1 :
                !s.Ticker.Contains(".") && EF.Functions.ILike(s.Name, $"%{query}%") ? 2 :
                s.Ticker.Contains(upperQuery) ? 3 : 4)
            .Take(50)
            .ToListAsync(ct);
    }
}