using MarketPal.Application.Common.Interfaces;
using MediatR;

namespace MarketPal.Application.Watchlist.Commands.CreateWatchlist;

public class CreateWatchlistHandler(IWatchlistRepository watchlistRepository)
    : IRequestHandler<CreateWatchlistCommand, CreateWatchlistResult>
{
    private const int MaxNameLength = 50;

    public async Task<CreateWatchlistResult> Handle(CreateWatchlistCommand request, CancellationToken ct)
    {
        var name = request.Name?.Trim() ?? string.Empty;

        if (string.IsNullOrEmpty(name) || name.Length > MaxNameLength)
            return new CreateWatchlistResult(CreateWatchlistOutcome.InvalidName, null);

        if (await watchlistRepository.ExistsByNameAsync(request.UserId, name, null, ct))
            return new CreateWatchlistResult(CreateWatchlistOutcome.DuplicateName, null);

        var now = DateTime.UtcNow;
        var watchlist = new Domain.Watchlist.Watchlist
        {
            Id = Guid.NewGuid(),
            UserId = request.UserId,
            Name = name,
            CreatedAt = now,
            UpdatedAt = now
        };

        watchlistRepository.Add(watchlist);
        await watchlistRepository.SaveChangesAsync(ct);

        return new CreateWatchlistResult(CreateWatchlistOutcome.Created, watchlist.Id);
    }
}
