using MarketPal.Application.Financials.Dtos;
using MediatR;

namespace MarketPal.Application.Financials.Queries.GetTtmMetricsBatch;

public record GetTtmMetricsBatchQuery(IReadOnlyCollection<string> Tickers, string[]? Properties = null)
    : IRequest<List<TtmMetricsBatchItemDto>>;
