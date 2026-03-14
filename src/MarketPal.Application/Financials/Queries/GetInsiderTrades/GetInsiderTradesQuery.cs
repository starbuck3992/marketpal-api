using MarketPal.Application.Financials.Dtos;
using MediatR;

namespace MarketPal.Application.Financials.Queries.GetInsiderTrades;

public record GetInsiderTradesQuery(string Ticker, int Limit, int Page) : IRequest<GetInsiderTradesResult>;

public record GetInsiderTradesResult(bool StockFound, List<InsiderTradeDto> Data);
