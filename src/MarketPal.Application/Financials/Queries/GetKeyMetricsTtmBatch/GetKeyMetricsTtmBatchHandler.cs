using MarketPal.Application.Common;
using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Financials.Dtos;
using MediatR;

namespace MarketPal.Application.Financials.Queries.GetKeyMetricsTtmBatch;

public class GetKeyMetricsTtmBatchHandler(
    IStockRepository stockRepository,
    IKeyMetricsTtmRepository keyMetricsTtmRepository)
    : IRequestHandler<GetKeyMetricsTtmBatchQuery, List<KeyMetricsTtmBatchItemDto>>
{
    public async Task<List<KeyMetricsTtmBatchItemDto>> Handle(GetKeyMetricsTtmBatchQuery request, CancellationToken ct)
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

        var metrics = await keyMetricsTtmRepository.GetByStockIdsAsync(tickerToId.Values.ToList(), ct);
        var byStockId = metrics.ToDictionary(m => m.StockId);

        var items = tickerToId
            .OrderBy(kv => kv.Key, StringComparer.Ordinal)
            .Select(kv => new KeyMetricsTtmBatchItemDto(
                kv.Key,
                byStockId.TryGetValue(kv.Value, out var m) ? KeyMetricsTtmDto.FromEntity(m) : null))
            .ToList();

        // Filter the (non-null) Data DTOs in place.
        PropertyFilter.Apply(
            items.Where(i => i.Data is not null).Select(i => i.Data!),
            PropertyFilter.Normalize(request.Properties));

        return items;
    }
}
