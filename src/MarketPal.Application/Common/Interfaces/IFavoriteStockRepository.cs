using MarketPal.Domain.Watchlist;

namespace MarketPal.Application.Common.Interfaces;

public interface IFavoriteStockRepository : IRepository<FavoriteStock>
{
    Task<FavoriteStock?> GetAsync(Guid userId, Guid stockId, CancellationToken ct = default);
    Task<bool> ExistsAsync(Guid userId, Guid stockId, CancellationToken ct = default);
    Task<List<string>> GetFavoriteTickersAsync(Guid userId, CancellationToken ct = default);
    Task<List<Guid>> GetFavoriteStockIdsAsync(Guid userId, CancellationToken ct = default);
    void Remove(FavoriteStock entity);
}
