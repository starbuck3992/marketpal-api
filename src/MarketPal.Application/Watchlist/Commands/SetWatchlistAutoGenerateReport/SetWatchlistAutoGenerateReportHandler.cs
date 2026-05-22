using MarketPal.Application.Common.Interfaces;
using MediatR;

namespace MarketPal.Application.Watchlist.Commands.SetWatchlistAutoGenerateReport;

public class SetWatchlistAutoGenerateReportHandler(IWatchlistRepository watchlistRepository)
    : IRequestHandler<SetWatchlistAutoGenerateReportCommand, SetWatchlistAutoGenerateReportResult>
{
    public async Task<SetWatchlistAutoGenerateReportResult> Handle(
        SetWatchlistAutoGenerateReportCommand request, CancellationToken ct)
    {
        var watchlist = await watchlistRepository.GetByIdForUserAsync(request.WatchlistId, request.UserId, ct);
        if (watchlist is null)
            return new SetWatchlistAutoGenerateReportResult(SetWatchlistAutoGenerateReportOutcome.NotFound);

        if (watchlist.AutoGenerateReport == request.Enabled)
            return new SetWatchlistAutoGenerateReportResult(SetWatchlistAutoGenerateReportOutcome.Updated);

        watchlist.AutoGenerateReport = request.Enabled;
        watchlist.UpdatedAt = DateTime.UtcNow;
        watchlistRepository.Update(watchlist);
        await watchlistRepository.SaveChangesAsync(ct);

        return new SetWatchlistAutoGenerateReportResult(SetWatchlistAutoGenerateReportOutcome.Updated);
    }
}
