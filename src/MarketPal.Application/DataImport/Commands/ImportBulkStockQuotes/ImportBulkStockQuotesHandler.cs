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

        while (request.MaxParts is null || part < request.MaxParts)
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
        var tickerIdMap = await _stockRepository.GetTickerIdMapAsync(tickers, ct);

        var stockIds = tickerIdMap.Values.ToList();
        var existingQuotes = await _stockQuoteRepository.GetByStockIdsAsync(stockIds, ct);
        var quoteByStockId = existingQuotes.ToDictionary(q => q.StockId);

        var now = DateTime.UtcNow;
        var updated = 0;

        foreach (var data in quotes)
        {
            if (!tickerIdMap.TryGetValue(data.Symbol.ToUpper(), out var stockId))
                continue;

            if (!quoteByStockId.TryGetValue(stockId, out var quote))
                continue;

            quote.Price = data.Price;
            quote.Change = data.Change;
            quote.ChangePct = data.ChangePct;
            quote.MarketCap = data.MarketCap;
            quote.YearLow = data.YearLow;
            quote.YearHigh = data.YearHigh;
            // FMP's stable quote/profile endpoints don't return shares outstanding;
            // MarketCap / Price is exact enough for percentage displays.
            quote.SharesOutstanding = ComputeSharesOutstanding(data.MarketCap, data.Price);
            quote.UpdatedAt = now;
            updated++;
        }

        await _stockQuoteRepository.SaveChangesAsync(ct);

        _logger.LogInformation("Part {Part}: fetched {Fetched}, matched {Matched}, updated {Updated}",
            part, quotes.Count, tickerIdMap.Count, updated);
    }

    // No real issuer has anywhere near a trillion shares — beyond that the input is
    // penny-stock garbage (price ~0.0001 against a junk market cap), which would also
    // overflow the numeric(18,4) column and sink the whole batch save.
    private const decimal MaxPlausibleSharesOutstanding = 1_000_000_000_000m;

    public static decimal? ComputeSharesOutstanding(decimal marketCap, decimal price)
    {
        if (price <= 0 || marketCap <= 0) return null;
        var shares = decimal.Round(marketCap / price);
        return shares < MaxPlausibleSharesOutstanding ? shares : null;
    }
}
