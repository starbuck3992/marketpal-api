using MarketPal.Application.Common.Interfaces;

namespace MarketPal.Application.Dashboard;

public class DashboardSourceResolver(
    IPortfolioRepository portfolioRepository,
    IWatchlistRepository watchlistRepository)
    : IDashboardSourceResolver
{
    public async Task<DashboardSource> ResolveAsync(Guid userId, Guid? watchlistId, CancellationToken ct = default)
    {
        // Default: the user's portfolio (always a valid source, even if empty).
        if (watchlistId is null)
        {
            var holdingIds = await portfolioRepository.GetHoldingStockIdsAsync(userId, ct);
            return new DashboardSource(true, holdingIds);
        }

        // Watchlist source — must be owned by the caller. 404-style "not found" otherwise
        // (don't leak existence of other users' watchlists).
        var watchlist = await watchlistRepository.GetByIdForUserAsync(watchlistId.Value, userId, ct);
        if (watchlist is null)
            return new DashboardSource(false, []);

        var stockIds = await watchlistRepository.GetStockIdsAsync(watchlistId.Value, ct);
        return new DashboardSource(true, stockIds);
    }
}
