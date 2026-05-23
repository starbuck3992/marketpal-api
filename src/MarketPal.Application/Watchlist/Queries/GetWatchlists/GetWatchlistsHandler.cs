using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Watchlist.Dtos;
using MediatR;

namespace MarketPal.Application.Watchlist.Queries.GetWatchlists;

public class GetWatchlistsHandler(IWatchlistRepository watchlistRepository)
    : IRequestHandler<GetWatchlistsQuery, List<WatchlistDto>>
{
    public async Task<List<WatchlistDto>> Handle(GetWatchlistsQuery request, CancellationToken ct)
    {
        var watchlists = await watchlistRepository.GetByUserIdAsync(request.UserId, ct);

        return watchlists
            .Select(w => new WatchlistDto(w.Id, w.Name, w.AutoGenerateReport, w.CreatedAt))
            .ToList();
    }
}
