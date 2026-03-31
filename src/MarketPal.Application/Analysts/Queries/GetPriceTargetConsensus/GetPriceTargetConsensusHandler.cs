using MarketPal.Application.Analysts.Dtos;
using MarketPal.Application.Common.Interfaces;
using MediatR;

namespace MarketPal.Application.Analysts.Queries.GetPriceTargetConsensus;

public class GetPriceTargetConsensusHandler(
    IStockRepository stockRepository,
    IFmpClient fmpClient)
    : IRequestHandler<GetPriceTargetConsensusQuery, GetPriceTargetConsensusResult>
{
    public async Task<GetPriceTargetConsensusResult> Handle(GetPriceTargetConsensusQuery request, CancellationToken ct)
    {
        var stock = await stockRepository.GetByTickerAsync(request.Ticker, ct);
        if (stock is null)
            return new GetPriceTargetConsensusResult(false, null);

        var data = await fmpClient.GetPriceTargetConsensusAsync(stock.Ticker, ct);
        if (data is null)
            return new GetPriceTargetConsensusResult(true, null);

        var dto = new PriceTargetConsensusDto(
            TargetHigh: data.TargetHigh,
            TargetLow: data.TargetLow,
            TargetConsensus: data.TargetConsensus
        );

        return new GetPriceTargetConsensusResult(true, dto);
    }
}
