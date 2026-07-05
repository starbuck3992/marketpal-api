using MarketPal.Application.Common.Interfaces;
using MarketPal.Domain.Market;
using MediatR;
using Microsoft.Extensions.Logging;

namespace MarketPal.Application.DataImport.Commands.ImportSp500HistoricalPrices;

public class ImportSp500HistoricalPricesHandler(
    IFmpClient fmpClient,
    IHistoricalPriceRepository historicalPriceRepository,
    ILogger<ImportSp500HistoricalPricesHandler> logger)
    : IRequestHandler<ImportSp500HistoricalPricesCommand, ImportSp500HistoricalPricesResult>
{
    // How far back to seed on the very first run, when no history is stored yet.
    private const int BackfillYears = 15;

    public async Task<ImportSp500HistoricalPricesResult> Handle(ImportSp500HistoricalPricesCommand request, CancellationToken ct)
    {
        var stockId = KnownStocks.Sp500TrId;
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        // High-water mark: continue from the latest stored day (re-fetching it is harmless — the
        // upsert skips it), or seed ~10 years on the first run when nothing is stored yet.
        var latest = await historicalPriceRepository.GetLatestDateAsync(stockId, PriceWindow.Daily, ct);
        var from = latest ?? today.AddYears(-BackfillYears);

        var prices = await fmpClient.GetHistoricalPriceEodAsync(
            KnownStocks.Sp500TrTicker,
            from.ToString("yyyy-MM-dd"),
            today.ToString("yyyy-MM-dd"),
            ct);

        if (prices.Count == 0)
        {
            logger.LogWarning(
                "ImportSp500HistoricalPrices: FMP returned no prices for {Ticker} from {From} to {To}",
                KnownStocks.Sp500TrTicker, from, today);
            return new ImportSp500HistoricalPricesResult(0, 0);
        }

        var rows = prices
            .Select(p => new HistoricalPrice
            {
                StockId = stockId,
                Date = p.Date,
                Price = p.Price,
                Volume = p.Volume,
                Window = PriceWindow.Daily
            })
            .ToList();

        var inserted = await historicalPriceRepository.UpsertAsync(rows, ct);

        logger.LogInformation(
            "ImportSp500HistoricalPrices: fetched {Fetched} from {From} to {To}, inserted {Inserted} new",
            prices.Count, from, today, inserted);

        return new ImportSp500HistoricalPricesResult(prices.Count, inserted);
    }
}
