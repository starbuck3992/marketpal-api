using MarketPal.Application.Common.Interfaces;
using MediatR;

namespace MarketPal.Application.Watchlist.Commands.RemoveStocksFromWatchlist;

public class RemoveStocksFromWatchlistHandler(
    IStockRepository stockRepository,
    IWatchlistRepository watchlistRepository)
    : IRequestHandler<RemoveStocksFromWatchlistCommand, RemoveStocksFromWatchlistResult>
{
    public async Task<RemoveStocksFromWatchlistResult> Handle(
        RemoveStocksFromWatchlistCommand request, CancellationToken ct)
    {
        var watchlist = await watchlistRepository.GetByIdForUserAsync(request.WatchlistId, request.UserId, ct);
        if (watchlist is null)
            return new RemoveStocksFromWatchlistResult(false, 0);

        var normalizedTickers = request.Tickers
            .Where(t => !string.IsNullOrWhiteSpace(t))
            .Select(t => t.Trim().ToUpper())
            .Distinct()
            .ToList();

        if (normalizedTickers.Count == 0)
            return new RemoveStocksFromWatchlistResult(true, 0);

        var tickerToId = await stockRepository.GetTickerIdMapAsync(normalizedTickers, ct);
        if (tickerToId.Count == 0)
            return new RemoveStocksFromWatchlistResult(true, 0);

        var removedCount = await watchlistRepository.RemoveWatchlistStocksAsync(
            request.WatchlistId, tickerToId.Values.ToList(), ct);

        return new RemoveStocksFromWatchlistResult(true, removedCount);
    }
}
