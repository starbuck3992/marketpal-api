using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Financials.Dtos;
using MediatR;

namespace MarketPal.Application.Financials.Queries.GetHistoricalPrice;

public class GetHistoricalPriceHandler(
    IStockRepository stockRepository,
    IFmpClient fmpClient)
    : IRequestHandler<GetHistoricalPriceQuery, GetHistoricalPriceResult>
{
    public async Task<GetHistoricalPriceResult> Handle(GetHistoricalPriceQuery request, CancellationToken ct)
    {
        var stock = await stockRepository.GetByTickerAsync(request.Ticker, ct);
        if (stock is null)
            return new GetHistoricalPriceResult(false, []);

        var data = await fmpClient.GetHistoricalPriceEodAsync(
            stock.Ticker, request.From, request.To, ct);

        var dtos = data.Select(d => new HistoricalPriceDto(
            Date: d.Date,
            Price: d.Price,
            Volume: d.Volume
        )).ToList();

        return new GetHistoricalPriceResult(true, dtos);
    }
}
