using MarketPal.Application.Common.Interfaces;
using MediatR;

namespace MarketPal.Application.Watchlist.Queries.GetWatchlistStocks;

public class GetWatchlistStocksHandler(IWatchlistRepository watchlistRepository)
    : IRequestHandler<GetWatchlistStocksQuery, GetWatchlistStocksResult>
{
    public async Task<GetWatchlistStocksResult> Handle(GetWatchlistStocksQuery request, CancellationToken ct)
    {
        var watchlist = await watchlistRepository.GetByIdForUserAsync(request.WatchlistId, request.UserId, ct);
        if (watchlist is null)
            return new GetWatchlistStocksResult(false, []);

        var tickers = await watchlistRepository.GetStockTickersAsync(request.WatchlistId, ct);
        return new GetWatchlistStocksResult(true, tickers);
    }
}
