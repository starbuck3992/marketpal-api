using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Watchlist.Dtos;
using MediatR;

namespace MarketPal.Application.Watchlist.Queries.GetWatchlistsContainingTicker;

public class GetWatchlistsContainingTickerHandler(IWatchlistRepository watchlistRepository)
    : IRequestHandler<GetWatchlistsContainingTickerQuery, List<WatchlistDto>>
{
    public async Task<List<WatchlistDto>> Handle(GetWatchlistsContainingTickerQuery request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Ticker))
            return [];

        var watchlists = await watchlistRepository.GetContainingTickerForUserAsync(
            request.Ticker, request.UserId, ct);

        return watchlists
            .Select(w => new WatchlistDto(w.Id, w.Name, w.AutoGenerateReport, w.CreatedAt))
            .ToList();
    }
}
