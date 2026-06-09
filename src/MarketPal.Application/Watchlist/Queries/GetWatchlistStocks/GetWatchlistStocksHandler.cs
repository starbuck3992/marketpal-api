using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Watchlist.Dtos;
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

        var stocks = await watchlistRepository.GetStocksWithDetailsAsync(request.WatchlistId, ct);

        var dtos = stocks
            .Select(ws => new WatchlistStockDto(
                ws.Stock.Ticker,
                ws.SellTarget,
                ws.BuyTarget,
                ws.Note,
                ws.Reason?.ToString()))
            .ToList();

        return new GetWatchlistStocksResult(true, dtos);
    }
}
