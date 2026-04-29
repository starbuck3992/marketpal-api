using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Common.Models;
using MediatR;

namespace MarketPal.Application.Market.Queries.GetStocksByTickers;

public class GetStocksByTickersHandler(IStockRepository stockRepository)
    : IRequestHandler<GetStocksByTickersQuery, List<StockSummaryDto>>
{
    public async Task<List<StockSummaryDto>> Handle(GetStocksByTickersQuery request, CancellationToken ct)
    {
        if (request.Tickers.Length == 0)
            return [];

        var normalized = request.Tickers
            .Where(t => !string.IsNullOrWhiteSpace(t))
            .Select(t => t.Trim().ToUpper())
            .Distinct()
            .ToList();

        if (normalized.Count == 0)
            return [];

        var stocks = await stockRepository.GetSummaryByTickersAsync(normalized, ct);
        if (stocks.Count == 0)
            return [];

        // Update LastRetrieval for every found stock — same hot-stock signal as the single-ticker path
        var now = DateTime.UtcNow;
        foreach (var stock in stocks)
        {
            stock.LastRetrieval = now;
            stockRepository.Update(stock);
        }
        await stockRepository.SaveChangesAsync(ct);

        return stocks.Select(s => new StockSummaryDto(
            Id: s.Id,
            Ticker: s.Ticker,
            Name: s.Name,
            Exchange: s.Exchange,
            Sector: s.Sector,
            Currency: s.Currency,
            LogoUrl: s.LogoUrl,
            Price: s.Quote?.Price,
            Change: s.Quote?.Change,
            ChangePct: s.Quote?.ChangePct,
            MarketCap: s.Quote?.MarketCap
        )).ToList();
    }
}
