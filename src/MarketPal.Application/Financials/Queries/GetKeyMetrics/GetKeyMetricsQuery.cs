using MarketPal.Application.Financials.Dtos;
using MediatR;

namespace MarketPal.Application.Financials.Queries.GetKeyMetrics;

public record GetKeyMetricsQuery(string Ticker, string Period, int Limit) : IRequest<GetKeyMetricsResult>;

public record GetKeyMetricsResult(bool StockFound, List<KeyMetricsDto> Data);
