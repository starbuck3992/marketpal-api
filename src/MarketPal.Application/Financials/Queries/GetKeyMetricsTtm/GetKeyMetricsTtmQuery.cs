using MarketPal.Application.Financials.Dtos;
using MediatR;

namespace MarketPal.Application.Financials.Queries.GetKeyMetricsTtm;

public record GetKeyMetricsTtmQuery(string Ticker, string[]? Properties = null)
    : IRequest<GetKeyMetricsTtmResult>;

public record GetKeyMetricsTtmResult(bool StockFound, KeyMetricsTtmDto? Data);
