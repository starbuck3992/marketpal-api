using MarketPal.Application.Common.Models;
using MediatR;

namespace MarketPal.Application.Market.Queries.SearchStocks;

public record SearchStocksQuery(string Query) : IRequest<List<StockSearchResultDto>>;