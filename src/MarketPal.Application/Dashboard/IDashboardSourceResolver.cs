namespace MarketPal.Application.Dashboard;

/// <summary>
/// The set of stocks a dashboard section should be computed over, plus whether the requested
/// source was valid. <see cref="Found"/> is false only when a watchlistId was given that the
/// user doesn't own; the portfolio (default) source is always found (possibly empty).
/// </summary>
public record DashboardSource(bool Found, List<Guid> StockIds);

/// <summary>
/// Resolves a dashboard request to its stock-id set: the user's portfolio (default, when
/// watchlistId is null) or one of their watchlists. Shared by every dashboard section
/// (earnings now; movers, insider, 13F later) so the portfolio-or-watchlist + ownership
/// logic lives in one place.
/// </summary>
public interface IDashboardSourceResolver
{
    Task<DashboardSource> ResolveAsync(Guid userId, Guid? watchlistId, CancellationToken ct = default);
}
