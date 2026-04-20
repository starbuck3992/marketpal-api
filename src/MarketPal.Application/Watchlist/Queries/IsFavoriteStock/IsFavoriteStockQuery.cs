using MediatR;

namespace MarketPal.Application.Watchlist.Queries.IsFavoriteStock;

public record IsFavoriteStockQuery(Guid UserId, string Ticker) : IRequest<IsFavoriteStockResult>;

public record IsFavoriteStockResult(bool StockFound, bool IsFavorite);
