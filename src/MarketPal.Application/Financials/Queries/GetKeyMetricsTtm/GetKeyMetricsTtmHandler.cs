using MarketPal.Application.Common;
using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Financials.Dtos;
using MediatR;

namespace MarketPal.Application.Financials.Queries.GetKeyMetricsTtm;

public class GetKeyMetricsTtmHandler(
    IStockRepository stockRepository,
    IKeyMetricsTtmRepository keyMetricsTtmRepository)
    : IRequestHandler<GetKeyMetricsTtmQuery, GetKeyMetricsTtmResult>
{
    public async Task<GetKeyMetricsTtmResult> Handle(GetKeyMetricsTtmQuery request, CancellationToken ct)
    {
        var stock = await stockRepository.GetByTickerAsync(request.Ticker, ct);
        if (stock is null)
            return new GetKeyMetricsTtmResult(false, null);

        var metrics = await keyMetricsTtmRepository.GetByStockIdAsync(stock.Id, ct);
        if (metrics is null)
            return new GetKeyMetricsTtmResult(true, null);

        var dto = KeyMetricsTtmDto.FromEntity(metrics);

        // PropertyFilter has no single-DTO overload — wrap, filter in place, unwrap.
        PropertyFilter.Apply([dto], PropertyFilter.Normalize(request.Properties));

        return new GetKeyMetricsTtmResult(true, dto);
    }
}
