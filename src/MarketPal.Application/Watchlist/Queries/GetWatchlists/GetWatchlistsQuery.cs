using MarketPal.Application.Watchlist.Dtos;
using MediatR;

namespace MarketPal.Application.Watchlist.Queries.GetWatchlists;

public record GetWatchlistsQuery(Guid UserId) : IRequest<List<WatchlistDto>>;
