using MarketPal.Application.Common.Interfaces;
using MarketPal.Domain.Watchlist;
using MediatR;

namespace MarketPal.Application.Watchlist.Commands.ToggleFavoriteStock;

public class ToggleFavoriteStockHandler(
    IStockRepository stockRepository,
    IFavoriteStockRepository favoriteStockRepository)
    : IRequestHandler<ToggleFavoriteStockCommand, ToggleFavoriteStockResult>
{
    public async Task<ToggleFavoriteStockResult> Handle(ToggleFavoriteStockCommand request, CancellationToken ct)
    {
        var stock = await stockRepository.GetByTickerAsync(request.Ticker, ct);
        if (stock is null)
            return new ToggleFavoriteStockResult(false, false);

        var existing = await favoriteStockRepository.GetAsync(request.UserId, stock.Id, ct);

        if (existing is not null)
        {
            favoriteStockRepository.Remove(existing);
            await favoriteStockRepository.SaveChangesAsync(ct);
            return new ToggleFavoriteStockResult(true, false);
        }

        var now = DateTime.UtcNow;
        var favorite = new FavoriteStock
        {
            Id = Guid.NewGuid(),
            UserId = request.UserId,
            StockId = stock.Id,
            CreatedAt = now,
            UpdatedAt = now
        };

        favoriteStockRepository.Add(favorite);
        await favoriteStockRepository.SaveChangesAsync(ct);
        return new ToggleFavoriteStockResult(true, true);
    }
}
