using MediatR;

namespace MarketPal.Application.Watchlist.Commands.DeleteWatchlist;

public record DeleteWatchlistCommand(Guid UserId, Guid WatchlistId) : IRequest<DeleteWatchlistResult>;

public record DeleteWatchlistResult(bool Deleted);
