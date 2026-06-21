using MarketPal.Domain.Watchlist;

namespace MarketPal.Application.Common.Interfaces;

public interface IWatchlistRepository : IRepository<Domain.Watchlist.Watchlist>
{
    Task<Domain.Watchlist.Watchlist?> GetByIdForUserAsync(Guid watchlistId, Guid userId, CancellationToken ct = default);
    Task<List<Domain.Watchlist.Watchlist>> GetByUserIdAsync(Guid userId, CancellationToken ct = default);
    Task<List<Domain.Watchlist.Watchlist>> GetContainingTickerForUserAsync(string ticker, Guid userId, CancellationToken ct = default);
    Task<bool> ExistsByNameAsync(Guid userId, string name, Guid? excludeWatchlistId = null, CancellationToken ct = default);
    void Remove(Domain.Watchlist.Watchlist entity);

    Task<List<string>> GetStockTickersAsync(Guid watchlistId, CancellationToken ct = default);
    Task<List<Guid>> GetStockIdsAsync(Guid watchlistId, CancellationToken ct = default);
    Task<List<WatchlistStock>> GetStocksWithDetailsAsync(Guid watchlistId, CancellationToken ct = default);
    Task<WatchlistStock?> GetWatchlistStockAsync(Guid watchlistId, Guid stockId, CancellationToken ct = default);
    Task<HashSet<Guid>> GetExistingStockIdsAsync(Guid watchlistId, List<Guid> stockIds, CancellationToken ct = default);
    void AddWatchlistStocks(List<WatchlistStock> entities);
    Task<int> RemoveWatchlistStocksAsync(Guid watchlistId, List<Guid> stockIds, CancellationToken ct = default);
}
