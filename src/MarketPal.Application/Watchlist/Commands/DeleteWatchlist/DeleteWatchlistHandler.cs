using MarketPal.Application.Common.Interfaces;
using MediatR;

namespace MarketPal.Application.Watchlist.Commands.DeleteWatchlist;

public class DeleteWatchlistHandler(IWatchlistRepository watchlistRepository)
    : IRequestHandler<DeleteWatchlistCommand, DeleteWatchlistResult>
{
    public async Task<DeleteWatchlistResult> Handle(DeleteWatchlistCommand request, CancellationToken ct)
    {
        var watchlist = await watchlistRepository.GetByIdForUserAsync(request.WatchlistId, request.UserId, ct);
        if (watchlist is null)
            return new DeleteWatchlistResult(false);

        watchlistRepository.Remove(watchlist);
        await watchlistRepository.SaveChangesAsync(ct);

        return new DeleteWatchlistResult(true);
    }
}
