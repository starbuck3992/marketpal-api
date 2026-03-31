using MarketPal.Application.Analysts.Dtos;
using MarketPal.Application.Common.Interfaces;
using MediatR;

namespace MarketPal.Application.Analysts.Queries.GetGradesConsensus;

public class GetGradesConsensusHandler(
    IStockRepository stockRepository,
    IFmpClient fmpClient)
    : IRequestHandler<GetGradesConsensusQuery, GetGradesConsensusResult>
{
    public async Task<GetGradesConsensusResult> Handle(GetGradesConsensusQuery request, CancellationToken ct)
    {
        var stock = await stockRepository.GetByTickerAsync(request.Ticker, ct);
        if (stock is null)
            return new GetGradesConsensusResult(false, null);

        var data = await fmpClient.GetGradesConsensusAsync(stock.Ticker, ct);
        if (data is null)
            return new GetGradesConsensusResult(true, null);

        var dto = new GradesConsensusDto(
            StrongBuy: data.StrongBuy,
            Buy: data.Buy,
            Hold: data.Hold,
            Sell: data.Sell,
            StrongSell: data.StrongSell,
            Consensus: data.Consensus
        );

        return new GetGradesConsensusResult(true, dto);
    }
}
