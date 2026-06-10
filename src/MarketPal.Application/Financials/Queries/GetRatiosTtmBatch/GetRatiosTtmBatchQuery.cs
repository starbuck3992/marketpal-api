using MarketPal.Application.Financials.Dtos;
using MediatR;

namespace MarketPal.Application.Financials.Queries.GetRatiosTtmBatch;

public record GetRatiosTtmBatchQuery(IReadOnlyCollection<string> Tickers, string[]? Properties = null)
    : IRequest<List<RatiosTtmBatchItemDto>>;
