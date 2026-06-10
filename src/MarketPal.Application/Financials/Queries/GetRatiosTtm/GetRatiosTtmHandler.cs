using MarketPal.Application.Common;
using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Financials.Dtos;
using MediatR;

namespace MarketPal.Application.Financials.Queries.GetRatiosTtm;

public class GetRatiosTtmHandler(
    IStockRepository stockRepository,
    IRatiosTtmRepository ratiosTtmRepository)
    : IRequestHandler<GetRatiosTtmQuery, GetRatiosTtmResult>
{
    public async Task<GetRatiosTtmResult> Handle(GetRatiosTtmQuery request, CancellationToken ct)
    {
        var stock = await stockRepository.GetByTickerAsync(request.Ticker, ct);
        if (stock is null)
            return new GetRatiosTtmResult(false, null);

        var ratios = await ratiosTtmRepository.GetByStockIdAsync(stock.Id, ct);
        if (ratios is null)
            return new GetRatiosTtmResult(true, null);

        var dto = RatiosTtmDto.FromEntity(ratios);

        // PropertyFilter has no single-DTO overload — wrap, filter in place, unwrap.
        PropertyFilter.Apply([dto], PropertyFilter.Normalize(request.Properties));

        return new GetRatiosTtmResult(true, dto);
    }
}
