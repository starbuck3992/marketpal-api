using MarketPal.Application.Common.Models;
using MediatR;

namespace MarketPal.Application.Market.Queries.GetStocksByTickers;

public record GetStocksByTickersQuery(string[] Tickers) : IRequest<List<StockSummaryDto>>;
