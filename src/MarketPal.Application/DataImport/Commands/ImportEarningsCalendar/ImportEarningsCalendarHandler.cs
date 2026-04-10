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

        // Load existing records (tracked) for upsert
        var stockIds = matched.Select(r => tickerIdMap[r.Symbol.ToUpper()]).Distinct().ToList();
        var existingRecords = await earningsCalendarRepository.GetByStockIdsAndDateRangeAsync(
            stockIds, request.From, request.To, ct);
        var existingByKey = existingRecords.ToDictionary(e => (e.StockId, e.Date));

        var toInsert = new List<EarningsCalendar>();
        var seenKeys = new HashSet<(Guid, DateOnly)>(existingByKey.Keys);
        var updatedCount = 0;
        var now = DateTime.UtcNow;

        foreach (var data in matched)
        {
            var stockId = tickerIdMap[data.Symbol.ToUpper()];
            var key = (stockId, data.Date);

            if (existingByKey.TryGetValue(key, out var existing))
            {
                // Update existing record
                existing.EpsActual = data.EpsActual;
                existing.EpsEstimated = data.EpsEstimated;
                existing.RevenueActual = data.RevenueActual;
                existing.RevenueEstimated = data.RevenueEstimated;
                existing.AnnouncementTime = data.AnnouncementTime;
                existing.FmpLastUpdated = data.LastUpdated;
                existing.UpdatedAt = now;
                updatedCount++;
            }
            else if (seenKeys.Add(key))
            {
                // Insert new record (seenKeys.Add prevents duplicates within the same batch)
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
        }

        // Save updates (existing tracked entities)
        if (updatedCount > 0)
            await earningsCalendarRepository.SaveChangesAsync(ct);

        // Batch insert new records
        if (toInsert.Count > 0)
        {
            earningsCalendarRepository.ClearChangeTracker();

            const int batchSize = 2000;
            for (var i = 0; i < toInsert.Count; i += batchSize)
            {
                var batch = toInsert.Skip(i).Take(batchSize).ToList();
                earningsCalendarRepository.AddRange(batch);
                await earningsCalendarRepository.SaveChangesAsync(ct);
                earningsCalendarRepository.ClearChangeTracker();
                logger.LogInformation("ImportEarningsCalendar: inserted batch {BatchNum}/{TotalBatches} ({BatchCount} records)",
                    i / batchSize + 1, (toInsert.Count + batchSize - 1) / batchSize, batch.Count);
            }
        }

        sw.Stop();
        logger.LogInformation(
            "ImportEarningsCalendar: fetched {Fetched}, matched {Matched}, updated {Updated}, inserted {Inserted} — completed in {ElapsedMs}ms",
            allRecords.Count, matched.Count, updatedCount, toInsert.Count, sw.ElapsedMilliseconds);
    }
}
