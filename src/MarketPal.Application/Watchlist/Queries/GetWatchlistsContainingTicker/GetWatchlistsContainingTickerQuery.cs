using MarketPal.Application.Watchlist.Dtos;
using MediatR;

namespace MarketPal.Application.Watchlist.Queries.GetWatchlistsContainingTicker;

/// <summary>
/// Returns the user's watchlists that contain the given ticker. Empty list if none.
/// Used by FE to show "this stock is in: My Tech, Long-term holds" labels.
/// </summary>
public record GetWatchlistsContainingTickerQuery(Guid UserId, string Ticker)
    : IRequest<List<WatchlistDto>>;
