using MarketPal.Application.Watchlist.Dtos;
using MediatR;

namespace MarketPal.Application.Watchlist.Queries.GetWatchlistStocks;

public record GetWatchlistStocksQuery(Guid UserId, Guid WatchlistId)
    : IRequest<GetWatchlistStocksResult>;

public record GetWatchlistStocksResult(bool WatchlistFound, List<WatchlistStockDto> Stocks);
