using MarketPal.Application.Common;
using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Financials.Dtos;
using MediatR;

namespace MarketPal.Application.Financials.Queries.GetTtmMetricsBatch;

public class GetTtmMetricsBatchHandler(
    IStockRepository stockRepository,
    IKeyMetricsTtmRepository keyMetricsTtmRepository,
    IRatiosTtmRepository ratiosTtmRepository)
    : IRequestHandler<GetTtmMetricsBatchQuery, List<TtmMetricsBatchItemDto>>
{
    public async Task<List<TtmMetricsBatchItemDto>> Handle(GetTtmMetricsBatchQuery request, CancellationToken ct)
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

        var stockIds = tickerToId.Values.ToList();
        var keyMetrics = (await keyMetricsTtmRepository.GetByStockIdsAsync(stockIds, ct)).ToDictionary(m => m.StockId);
        var ratios = (await ratiosTtmRepository.GetByStockIdsAsync(stockIds, ct)).ToDictionary(r => r.StockId);

        var items = tickerToId
            .OrderBy(kv => kv.Key, StringComparer.Ordinal)
            .Select(kv =>
            {
                var km = keyMetrics.GetValueOrDefault(kv.Value);
                var r = ratios.GetValueOrDefault(kv.Value);
                var data = km is null && r is null ? null : TtmMetricsDto.FromEntities(km, r);
                return new TtmMetricsBatchItemDto(kv.Key, data);
            })
            .ToList();

        // Filter the (non-null) Data DTOs in place.
        PropertyFilter.Apply(
            items.Where(i => i.Data is not null).Select(i => i.Data!),
            PropertyFilter.Normalize(request.Properties));

        return items;
    }
}
