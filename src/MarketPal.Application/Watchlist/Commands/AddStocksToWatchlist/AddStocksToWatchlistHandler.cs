using MarketPal.Application.Common.Interfaces;
using MarketPal.Domain.Market;
using MarketPal.Domain.Watchlist;
using MediatR;

namespace MarketPal.Application.Watchlist.Commands.AddStocksToWatchlist;

public class AddStocksToWatchlistHandler(
    IStockRepository stockRepository,
    IWatchlistRepository watchlistRepository)
    : IRequestHandler<AddStocksToWatchlistCommand, AddStocksToWatchlistResult>
{
    public async Task<AddStocksToWatchlistResult> Handle(AddStocksToWatchlistCommand request, CancellationToken ct)
    {
        var watchlist = await watchlistRepository.GetByIdForUserAsync(request.WatchlistId, request.UserId, ct);
        if (watchlist is null)
            return new AddStocksToWatchlistResult(false, 0, []);

        // Normalize tickers: uppercase + dedupe
        var normalizedTickers = request.Tickers
            .Where(t => !string.IsNullOrWhiteSpace(t))
            .Select(t => t.Trim().ToUpper())
            .Distinct()
            .ToList();

        if (normalizedTickers.Count == 0)
            return new AddStocksToWatchlistResult(true, 0, []);

        // Resolve tickers -> stock IDs (Stock-typed only — indices like ^SP500TR aren't holdings)
        var tickerToId = await stockRepository.GetTickerIdMapAsync(normalizedTickers, AssetType.Stock, ct);

        var notFoundTickers = normalizedTickers
            .Where(t => !tickerToId.ContainsKey(t))
            .ToList();

        if (tickerToId.Count == 0)
            return new AddStocksToWatchlistResult(true, 0, notFoundTickers);

        // Skip stocks already in the watchlist
        var candidateStockIds = tickerToId.Values.ToList();
        var existingStockIds = await watchlistRepository.GetExistingStockIdsAsync(
            request.WatchlistId, candidateStockIds, ct);

        var toInsertStockIds = candidateStockIds
            .Where(id => !existingStockIds.Contains(id))
            .ToList();

        if (toInsertStockIds.Count == 0)
            return new AddStocksToWatchlistResult(true, 0, notFoundTickers);

        var now = DateTime.UtcNow;
        var toInsert = toInsertStockIds.Select(stockId => new WatchlistStock
        {
            Id = Guid.NewGuid(),
            WatchlistId = request.WatchlistId,
            StockId = stockId,
            CreatedAt = now,
            UpdatedAt = now
        }).ToList();

        watchlistRepository.AddWatchlistStocks(toInsert);
        await watchlistRepository.SaveChangesAsync(ct);

        return new AddStocksToWatchlistResult(true, toInsert.Count, notFoundTickers);
    }
}
