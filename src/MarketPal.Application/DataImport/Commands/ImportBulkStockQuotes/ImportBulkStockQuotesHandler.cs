using System.Diagnostics;
using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Common.Models.FmpClient;
using MediatR;
using Microsoft.Extensions.Logging;

namespace MarketPal.Application.DataImport.Commands.ImportBulkStockQuotes;

public class ImportBulkStockQuotesHandler : IRequestHandler<ImportBulkStockQuotesCommand>
{
    private readonly IFmpClient _fmpClient;
    private readonly IStockRepository _stockRepository;
    private readonly IStockQuoteRepository _stockQuoteRepository;
    private readonly ILogger<ImportBulkStockQuotesHandler> _logger;

    public ImportBulkStockQuotesHandler(
        IFmpClient fmpClient,
        IStockRepository stockRepository,
        IStockQuoteRepository stockQuoteRepository,
        ILogger<ImportBulkStockQuotesHandler> logger)
    {
        _fmpClient = fmpClient;
        _stockRepository = stockRepository;
        _stockQuoteRepository = stockQuoteRepository;
        _logger = logger;
    }

    public async Task Handle(ImportBulkStockQuotesCommand request, CancellationToken ct)
    {
        _logger.LogInformation("ImportBulkStockQuotes started");
        var sw = Stopwatch.StartNew();
        var part = 0;

        while (true)
        {
            var quotes = await _fmpClient.GetBulkStockQuotesAsync(part, ct);

            if (quotes.Count == 0)
                break;

            await UpdateQuotesAsync(quotes, part, ct);
            part++;
        }

        sw.Stop();
        _logger.LogInformation("ImportBulkStockQuotes completed in {ElapsedMs}ms — total parts: {Parts}", sw.ElapsedMilliseconds, part);
    }

    private async Task UpdateQuotesAsync(List<FmpStockQuoteData> quotes, int part, CancellationToken ct)
    {
        var tickers = quotes.Select(q => q.Symbol.ToUpper()).Distinct().ToList();
        var stocks = await _stockRepository.GetByTickersAsync(tickers, ct);
        var stockByTicker = stocks.ToDictionary(s => s.Ticker.ToUpper());

        var stockIds = stockByTicker.Values.Select(s => s.Id).ToList();
        var existingQuotes = await _stockQuoteRepository.GetByStockIdsAsync(stockIds, ct);
        var quoteByStockId = existingQuotes.ToDictionary(q => q.StockId);

        var now = DateTime.UtcNow;
        var updated = 0;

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
            updated++;
        }

        await _stockQuoteRepository.SaveChangesAsync(ct);

        _logger.LogInformation("Part {Part}: fetched {Fetched}, matched {Matched}, updated {Updated}",
            part, quotes.Count, stockByTicker.Count, updated);
    }
}
