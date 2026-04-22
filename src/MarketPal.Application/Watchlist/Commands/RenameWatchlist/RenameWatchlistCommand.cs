using MediatR;

namespace MarketPal.Application.Watchlist.Commands.RenameWatchlist;

public record RenameWatchlistCommand(Guid UserId, Guid WatchlistId, string Name) : IRequest<RenameWatchlistResult>;

public enum RenameWatchlistOutcome
{
    Renamed,
    NotFound,
    InvalidName,
    DuplicateName
}

public record RenameWatchlistResult(RenameWatchlistOutcome Outcome);
