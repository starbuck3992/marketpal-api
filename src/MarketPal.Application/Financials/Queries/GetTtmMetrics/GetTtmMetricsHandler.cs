using MarketPal.Application.Common;
using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Financials.Dtos;
using MediatR;

namespace MarketPal.Application.Financials.Queries.GetTtmMetrics;

public class GetTtmMetricsHandler(
    IStockRepository stockRepository,
    IKeyMetricsTtmRepository keyMetricsTtmRepository,
    IRatiosTtmRepository ratiosTtmRepository)
    : IRequestHandler<GetTtmMetricsQuery, GetTtmMetricsResult>
{
    public async Task<GetTtmMetricsResult> Handle(GetTtmMetricsQuery request, CancellationToken ct)
    {
        var stock = await stockRepository.GetByTickerAsync(request.Ticker, ct);
        if (stock is null)
            return new GetTtmMetricsResult(false, null);

        var keyMetrics = await keyMetricsTtmRepository.GetByStockIdAsync(stock.Id, ct);
        var ratios = await ratiosTtmRepository.GetByStockIdAsync(stock.Id, ct);

        // Stock exists but no TTM data on either table yet.
        if (keyMetrics is null && ratios is null)
            return new GetTtmMetricsResult(true, null);

        var dto = TtmMetricsDto.FromEntities(keyMetrics, ratios);

        // PropertyFilter has no single-DTO overload — wrap, filter in place, unwrap.
        PropertyFilter.Apply([dto], PropertyFilter.Normalize(request.Properties));

        return new GetTtmMetricsResult(true, dto);
    }
}
