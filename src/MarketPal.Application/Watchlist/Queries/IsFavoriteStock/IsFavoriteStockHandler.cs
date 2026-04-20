using MarketPal.Application.Common.Interfaces;
using MediatR;

namespace MarketPal.Application.Watchlist.Queries.IsFavoriteStock;

public class IsFavoriteStockHandler(
    IStockRepository stockRepository,
    IFavoriteStockRepository favoriteStockRepository)
    : IRequestHandler<IsFavoriteStockQuery, IsFavoriteStockResult>
{
    public async Task<IsFavoriteStockResult> Handle(IsFavoriteStockQuery request, CancellationToken ct)
    {
        var stock = await stockRepository.GetByTickerAsync(request.Ticker, ct);
        if (stock is null)
            return new IsFavoriteStockResult(false, false);

        var isFavorite = await favoriteStockRepository.ExistsAsync(request.UserId, stock.Id, ct);
        return new IsFavoriteStockResult(true, isFavorite);
    }
}
