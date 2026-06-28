using MarketPal.Application.Common.Models;
using MediatR;

namespace MarketPal.Application.Market.Queries.GetStockByTicker;

public record GetStockByTickerQuery(string Ticker, Guid UserId) : IRequest<StockDetailDto?>;
