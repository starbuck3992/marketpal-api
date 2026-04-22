using MediatR;

namespace MarketPal.Application.Watchlist.Commands.AddStocksToWatchlist;

public record AddStocksToWatchlistCommand(Guid UserId, Guid WatchlistId, List<string> Tickers)
    : IRequest<AddStocksToWatchlistResult>;

public record AddStocksToWatchlistResult(
    bool WatchlistFound,
    int AddedCount,
    List<string> NotFoundTickers);
