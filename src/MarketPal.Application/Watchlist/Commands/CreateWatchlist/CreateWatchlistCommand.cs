using MediatR;

namespace MarketPal.Application.Watchlist.Commands.CreateWatchlist;

public record CreateWatchlistCommand(Guid UserId, string Name) : IRequest<CreateWatchlistResult>;

public enum CreateWatchlistOutcome
{
    Created,
    InvalidName,
    DuplicateName
}

public record CreateWatchlistResult(CreateWatchlistOutcome Outcome, Guid? WatchlistId);
