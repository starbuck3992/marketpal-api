using MediatR;

namespace MarketPal.Application.Watchlist.Commands.SetWatchlistAutoGenerateReport;

public record SetWatchlistAutoGenerateReportCommand(Guid UserId, Guid WatchlistId, bool Enabled)
    : IRequest<SetWatchlistAutoGenerateReportResult>;

public enum SetWatchlistAutoGenerateReportOutcome
{
    Updated,
    NotFound
}

public record SetWatchlistAutoGenerateReportResult(SetWatchlistAutoGenerateReportOutcome Outcome);
