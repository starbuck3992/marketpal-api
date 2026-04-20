using MarketPal.Application.Common.Interfaces;
using MediatR;

namespace MarketPal.Application.Watchlist.Queries.GetFavoriteStocks;

public class GetFavoriteStocksHandler(IFavoriteStockRepository favoriteStockRepository)
    : IRequestHandler<GetFavoriteStocksQuery, List<string>>
{
    public async Task<List<string>> Handle(GetFavoriteStocksQuery request, CancellationToken ct)
    {
        return await favoriteStockRepository.GetFavoriteTickersAsync(request.UserId, ct);
    }
}
