using MarketPal.Application.Financials.Dtos;
using MediatR;

namespace MarketPal.Application.Financials.Queries.GetRatios;

public record GetRatiosQuery(string Ticker, string Period, int Limit) : IRequest<GetRatiosResult>;

public record GetRatiosResult(bool StockFound, List<RatiosDto> Data);
