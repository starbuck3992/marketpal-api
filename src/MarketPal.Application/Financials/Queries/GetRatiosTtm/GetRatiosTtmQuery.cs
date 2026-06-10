using MarketPal.Application.Financials.Dtos;
using MediatR;

namespace MarketPal.Application.Financials.Queries.GetRatiosTtm;

public record GetRatiosTtmQuery(string Ticker, string[]? Properties = null)
    : IRequest<GetRatiosTtmResult>;

public record GetRatiosTtmResult(bool StockFound, RatiosTtmDto? Data);
