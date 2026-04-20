using MediatR;

namespace MarketPal.Application.Watchlist.Queries.GetFavoriteStocks;

public record GetFavoriteStocksQuery(Guid UserId) : IRequest<List<string>>;
