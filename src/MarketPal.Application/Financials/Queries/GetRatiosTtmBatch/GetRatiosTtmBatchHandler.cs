using MarketPal.Application.Common;
using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Financials.Dtos;
using MediatR;

namespace MarketPal.Application.Financials.Queries.GetRatiosTtmBatch;

public class GetRatiosTtmBatchHandler(
    IStockRepository stockRepository,
    IRatiosTtmRepository ratiosTtmRepository)
    : IRequestHandler<GetRatiosTtmBatchQuery, List<RatiosTtmBatchItemDto>>
{
    public async Task<List<RatiosTtmBatchItemDto>> Handle(GetRatiosTtmBatchQuery request, CancellationToken ct)
    {
        var tickers = request.Tickers
            .Where(t => !string.IsNullOrWhiteSpace(t))
            .Select(t => t.Trim().ToUpper())
            .Distinct()
            .ToList();

        if (tickers.Count == 0)
            return [];

        // Resolve tickers -> stock IDs. Unknown tickers are simply absent from the map.
        var tickerToId = await stockRepository.GetTickerIdMapAsync(tickers, ct);
        if (tickerToId.Count == 0)
            return [];

        var ratios = await ratiosTtmRepository.GetByStockIdsAsync(tickerToId.Values.ToList(), ct);
        var byStockId = ratios.ToDictionary(r => r.StockId);

        var items = tickerToId
            .OrderBy(kv => kv.Key, StringComparer.Ordinal)
            .Select(kv => new RatiosTtmBatchItemDto(
                kv.Key,
                byStockId.TryGetValue(kv.Value, out var r) ? RatiosTtmDto.FromEntity(r) : null))
            .ToList();

        // Filter the (non-null) Data DTOs in place.
        PropertyFilter.Apply(
            items.Where(i => i.Data is not null).Select(i => i.Data!),
            PropertyFilter.Normalize(request.Properties));

        return items;
    }
}
