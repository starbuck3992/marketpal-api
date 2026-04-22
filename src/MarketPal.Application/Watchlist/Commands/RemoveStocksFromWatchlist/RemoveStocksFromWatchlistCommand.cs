using MediatR;

namespace MarketPal.Application.Watchlist.Commands.RemoveStocksFromWatchlist;

public record RemoveStocksFromWatchlistCommand(Guid UserId, Guid WatchlistId, List<string> Tickers)
    : IRequest<RemoveStocksFromWatchlistResult>;

public record RemoveStocksFromWatchlistResult(bool WatchlistFound, int RemovedCount);
