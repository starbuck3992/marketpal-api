using MarketPal.Application.Common.Interfaces;
using MediatR;

namespace MarketPal.Application.Watchlist.Commands.RenameWatchlist;

public class RenameWatchlistHandler(IWatchlistRepository watchlistRepository)
    : IRequestHandler<RenameWatchlistCommand, RenameWatchlistResult>
{
    private const int MaxNameLength = 50;

    public async Task<RenameWatchlistResult> Handle(RenameWatchlistCommand request, CancellationToken ct)
    {
        var name = request.Name?.Trim() ?? string.Empty;

        if (string.IsNullOrEmpty(name) || name.Length > MaxNameLength)
            return new RenameWatchlistResult(RenameWatchlistOutcome.InvalidName);

        var watchlist = await watchlistRepository.GetByIdForUserAsync(request.WatchlistId, request.UserId, ct);
        if (watchlist is null)
            return new RenameWatchlistResult(RenameWatchlistOutcome.NotFound);

        if (watchlist.Name == name)
            return new RenameWatchlistResult(RenameWatchlistOutcome.Renamed);

        if (await watchlistRepository.ExistsByNameAsync(request.UserId, name, request.WatchlistId, ct))
            return new RenameWatchlistResult(RenameWatchlistOutcome.DuplicateName);

        watchlist.Name = name;
        watchlist.UpdatedAt = DateTime.UtcNow;
        watchlistRepository.Update(watchlist);
        await watchlistRepository.SaveChangesAsync(ct);

        return new RenameWatchlistResult(RenameWatchlistOutcome.Renamed);
    }
}
