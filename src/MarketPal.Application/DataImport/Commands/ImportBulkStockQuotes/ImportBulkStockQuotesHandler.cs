using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Common.Models.FmpClient;
using MediatR;

namespace MarketPal.Application.DataImport.Commands.ImportBulkStockQuotes;

public class ImportBulkStockQuotesHandler : IRequestHandler<ImportBulkStockQuotesCommand>
{
    private readonly IFmpClient _fmpClient;
    private readonly IStockRepository _stockRepository;
    private readonly IStockQuoteRepository _stockQuoteRepository;

    public ImportBulkStockQuotesHandler(
        IFmpClient fmpClient,
        IStockRepository stockRepository,
        IStockQuoteRepository stockQuoteRepository)
    {
        _fmpClient = fmpClient;
        _stockRepository = stockRepository;
        _stockQuoteRepository = stockQuoteRepository;
    }

    public async Task Handle(ImportBulkStockQuotesCommand request, CancellationToken ct)
    {
        var part = 0;

        while (true)
        {
            var quotes = await _fmpClient.GetBulkStockQuotesAsync(part, ct);

            if (quotes.Count == 0)
                break;

            await UpdateQuotesAsync(quotes, ct);
            part++;
        }
    }

    private async Task UpdateQuotesAsync(List<FmpStockQuoteData> quotes, CancellationToken ct)
    {
        var tickers = quotes.Select(q => q.Symbol.ToUpper()).Distinct().ToList();
        var stocks = await _stockRepository.GetByTickersAsync(tickers, ct);
        var stockByTicker = stocks.ToDictionary(s => s.Ticker.ToUpper());

        var stockIds = stockByTicker.Values.Select(s => s.Id).ToList();
        var existingQuotes = await _stockQuoteRepository.GetByStockIdsAsync(stockIds, ct);
        var quoteByStockId = existingQuotes.ToDictionary(q => q.StockId);

        var now = DateTime.UtcNow;

        foreach (var data in quotes)
        {
            if (!stockByTicker.TryGetValue(data.Symbol.ToUpper(), out var stock))
                continue;

            if (!quoteByStockId.TryGetValue(stock.Id, out var quote))
                continue;

            quote.Price = data.Price;
            quote.Change = data.Change;
            quote.ChangePct = data.ChangePct;
            quote.MarketCap = data.MarketCap;
            quote.UpdatedAt = now;
        }

        await _stockQuoteRepository.SaveChangesAsync(ct);
    }
}
