using System.Diagnostics;
using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Common.Models.FmpClient;
using MarketPal.Domain.Financials;
using MediatR;
using Microsoft.Extensions.Logging;

namespace MarketPal.Application.DataImport.Commands.ImportEarningsCalendar;

public class ImportEarningsCalendarHandler(
    IFmpClient fmpClient,
    IStockRepository stockRepository,
    IEarningsCalendarRepository earningsCalendarRepository,
    ILogger<ImportEarningsCalendarHandler> logger)
    : IRequestHandler<ImportEarningsCalendarCommand>
{
    public async Task Handle(ImportEarningsCalendarCommand request, CancellationToken ct)
    {
        logger.LogInformation("ImportEarningsCalendar started — from={From}, to={To}", request.From, request.To);
        var sw = Stopwatch.StartNew();

        // Fetch all pages from FMP
        var allRecords = new List<FmpEarningsCalendarData>();
        var page = 0;
        const int maxPages = 50;

        while (page < maxPages)
        {
            var batch = await fmpClient.GetEarningsCalendarAsync(request.From, request.To, page, ct);
            if (batch.Count == 0) break;

            allRecords.AddRange(batch);
            logger.LogInformation("ImportEarningsCalendar: fetched page {Page} — {Count} records", page, batch.Count);
            page++;
        }

        if (page >= maxPages)
            logger.LogWarning("ImportEarningsCalendar: reached max page limit ({MaxPages}), some data may be missing", maxPages);

        if (allRecords.Count == 0)
        {
            logger.LogWarning("ImportEarningsCalendar: no data returned from FMP");
            return;
        }

        // Filter out records with invalid dates
        var validRecords = allRecords.Where(r => r.Date != default).ToList();

        // Match tickers to known stocks
        var tickers = validRecords.Select(r => r.Symbol.ToUpper()).Distinct().ToList();
        var tickerIdMap = await stockRepository.GetTickerIdMapAsync(tickers, ct);

        var matched = validRecords
            .Where(r => tickerIdMap.ContainsKey(r.Symbol.ToUpper()))
            .ToList();

        if (matched.Count == 0)
        {
            logger.LogWarning("ImportEarningsCalendar: no matching stocks found");
            return;
        }

        // Build the new record set, deduplicating (StockId, Date) pairs within the batch.
        // The repository will atomically delete existing rows for these stocks in the date
        // range and insert these new ones — handles cases where FMP shifts a ticker's
        // earnings date so the stale record is removed instead of accumulating.
        var seenKeys = new HashSet<(Guid, DateOnly)>();
        var stockIds = new HashSet<Guid>();
        var toInsert = new List<EarningsCalendar>(matched.Count);
        var now = DateTime.UtcNow;

        foreach (var data in matched)
        {
            var stockId = tickerIdMap[data.Symbol.ToUpper()];
            stockIds.Add(stockId);

            if (!seenKeys.Add((stockId, data.Date)))
                continue;

            toInsert.Add(new EarningsCalendar
            {
                Id = Guid.NewGuid(),
                StockId = stockId,
                Date = data.Date,
                EpsActual = data.EpsActual,
                EpsEstimated = data.EpsEstimated,
                RevenueActual = data.RevenueActual,
                RevenueEstimated = data.RevenueEstimated,
                AnnouncementTime = data.AnnouncementTime,
                FmpLastUpdated = data.LastUpdated,
                CreatedAt = now,
                UpdatedAt = now
            });
        }

        var (deleted, inserted, updated) = await earningsCalendarRepository.UpsertForStocksInRangeAsync(
            stockIds, request.From, request.To, toInsert, ct);

        sw.Stop();
        logger.LogInformation(
            "ImportEarningsCalendar: fetched {Fetched}, matched {Matched}, deleted {Deleted}, inserted {Inserted}, updated {Updated} — completed in {ElapsedMs}ms",
            allRecords.Count, matched.Count, deleted, inserted, updated, sw.ElapsedMilliseconds);
    }
}
