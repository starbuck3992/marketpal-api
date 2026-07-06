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
            .Select(s => new { Cusip = s.Cusip!, s.Id })
            .ToListAsync(ct);

        // One CUSIP → one security; dedupe defensively (keep first) in case of dirty data.
        return rows
            .GroupBy(r => r.Cusip)
            .ToDictionary(g => g.Key, g => g.First().Id);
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