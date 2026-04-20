using MediatR;

namespace MarketPal.Application.Watchlist.Commands.ToggleFavoriteStock;

public record ToggleFavoriteStockCommand(Guid UserId, string Ticker) : IRequest<ToggleFavoriteStockResult>;

public record ToggleFavoriteStockResult(bool StockFound, bool IsFavorite);
