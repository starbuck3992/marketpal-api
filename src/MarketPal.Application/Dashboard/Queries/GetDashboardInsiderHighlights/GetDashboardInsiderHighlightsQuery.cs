using MarketPal.Application.Dashboard.Dtos;
using MediatR;

namespace MarketPal.Application.Dashboard.Queries.GetDashboardInsiderHighlights;

/// <summary>
/// The most significant recent <b>open-market</b> insider trades (purchases/sales, by dollar value)
/// for the dashboard source (portfolio when <paramref name="WatchlistId"/> is null, else that
/// watchlist) — slim items for the dashboard strip. Routine compensation (RSU vesting, option
/// exercises, awards, gifts) is excluded because those carry a $0 transaction price and aren't a
/// conviction signal.
/// </summary>
public record GetDashboardInsiderHighlightsQuery(Guid UserId, Guid? WatchlistId, int Limit = 5)
    : IRequest<GetDashboardInsiderHighlightsResult>;

/// <summary><see cref="SourceFound"/> is false when a watchlistId was given that the user doesn't own.</summary>
public record GetDashboardInsiderHighlightsResult(bool SourceFound, List<DashboardInsiderItemDto> Items);
