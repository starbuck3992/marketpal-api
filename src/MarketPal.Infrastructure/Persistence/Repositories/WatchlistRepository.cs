using MarketPal.Application.Common.Interfaces;
using MarketPal.Domain.Watchlist;
using Microsoft.EntityFrameworkCore;

namespace MarketPal.Infrastructure.Persistence.Repositories;

public class WatchlistRepository : RepositoryBase<Domain.Watchlist.Watchlist>, IWatchlistRepository
{
    private readonly AppDbContext _context;

    public WatchlistRepository(AppDbContext context) : base(context)
    {
        _context = context;
    }

    public async Task<Domain.Watchlist.Watchlist?> GetByIdForUserAsync(
        Guid watchlistId, Guid userId, CancellationToken ct = default)
    {
        return await _context.Watchlists
            .SingleOrDefaultAsync(w => w.Id == watchlistId && w.UserId == userId, ct);
    }

    public async Task<List<Domain.Watchlist.Watchlist>> GetByUserIdAsync(
        Guid userId, CancellationToken ct = default)
    {
        return await _context.Watchlists
            .AsNoTracking()
            .Where(w => w.UserId == userId)
            .OrderBy(w => w.CreatedAt)
            .ToListAsync(ct);
    }

    public async Task<List<Domain.Watchlist.Watchlist>> GetContainingTickerForUserAsync(
        string ticker, Guid userId, CancellationToken ct = default)
    {
        var upper = ticker.Trim().ToUpper();
        return await _context.Watchlists
            .AsNoTracking()
            .Where(w => w.UserId == userId
                        && w.WatchlistStocks.Any(ws => ws.Stock.Ticker.ToUpper() == upper))
            .OrderBy(w => w.CreatedAt)
            .ToListAsync(ct);
    }

    public async Task<bool> ExistsByNameAsync(
        Guid userId, string name, Guid? excludeWatchlistId = null, CancellationToken ct = default)
    {
        var query = _context.Watchlists
            .Where(w => w.UserId == userId && w.Name == name);

        if (excludeWatchlistId.HasValue)
            query = query.Where(w => w.Id != excludeWatchlistId.Value);

        return await query.AnyAsync(ct);
    }

    public void Remove(Domain.Watchlist.Watchlist entity)
    {
        _context.Watchlists.Remove(entity);
    }

    public async Task<List<string>> GetStockTickersAsync(
        Guid watchlistId, CancellationToken ct = default)
    {
        return await _context.WatchlistStocks
            .AsNoTracking()
            .Where(ws => ws.WatchlistId == watchlistId)
            .OrderBy(ws => ws.CreatedAt)
            .Select(ws => ws.Stock.Ticker)
            .ToListAsync(ct);
    }

    public async Task<HashSet<Guid>> GetExistingStockIdsAsync(
        Guid watchlistId, List<Guid> stockIds, CancellationToken ct = default)
    {
        var existing = await _context.WatchlistStocks
            .Where(ws => ws.WatchlistId == watchlistId && stockIds.Contains(ws.StockId))
            .Select(ws => ws.StockId)
            .ToListAsync(ct);

        return existing.ToHashSet();
    }

    public void AddWatchlistStocks(List<WatchlistStock> entities)
    {
        _context.WatchlistStocks.AddRange(entities);
    }

    public async Task<int> RemoveWatchlistStocksAsync(
        Guid watchlistId, List<Guid> stockIds, CancellationToken ct = default)
    {
        return await _context.WatchlistStocks
            .Where(ws => ws.WatchlistId == watchlistId && stockIds.Contains(ws.StockId))
            .ExecuteDeleteAsync(ct);
    }
}
