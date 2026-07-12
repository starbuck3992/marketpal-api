using MarketPal.Application.Investors.Dtos;
using MediatR;

namespace MarketPal.Application.Investors.Queries.GetStockAllInvestors;

public record GetStockAllInvestorsQuery(
    string Ticker,
    int Page = 1,
    int PageSize = 50) : IRequest<GetStockAllInvestorsResult>;

public record GetStockAllInvestorsResult(
    bool StockFound,
    StockAllInvestorsDto? Data);
