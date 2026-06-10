using MarketPal.Application.Financials.Dtos;
using MediatR;

namespace MarketPal.Application.Financials.Queries.GetKeyMetricsTtmBatch;

public record GetKeyMetricsTtmBatchQuery(IReadOnlyCollection<string> Tickers, string[]? Properties = null)
    : IRequest<List<KeyMetricsTtmBatchItemDto>>;
