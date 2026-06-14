using MarketPal.Application.Financials.Dtos;
using MediatR;

namespace MarketPal.Application.Financials.Queries.GetTtmMetrics;

public record GetTtmMetricsQuery(string Ticker, string[]? Properties = null)
    : IRequest<GetTtmMetricsResult>;

public record GetTtmMetricsResult(bool StockFound, TtmMetricsDto? Data);
