using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.DataImport.Commands.ImportFilerSnapshots;
using MarketPal.Domain.Investors;
using MediatR;
using Microsoft.Extensions.Logging;

namespace MarketPal.Application.DataImport.Commands.CheckNewFilings;

public class CheckNewFilingsHandler(
    IFmpClient fmp,
    IFilerRepository filerRepo,
    IFilerFilingRepository filingRepo,
    ISender sender,
    ILogger<CheckNewFilingsHandler> logger)
    : IRequestHandler<CheckNewFilingsCommand, CheckNewFilingsResult>
{
    private const int PageLimit = 100;
    // A fresh filing usually means new holdings — pull the newest quarters only;
    // an amendment restates the same quarter, which maxQuarters=2 also covers.
    private const int SyncMaxQuarters = 2;

    public async Task<CheckNewFilingsResult> Handle(CheckNewFilingsCommand request, CancellationToken ct)
    {
        var featuredByCik = await filerRepo.GetFeaturedCikIdMapAsync(ct);
        if (featuredByCik.Count == 0)
            return new CheckNewFilingsResult(0, 0, 0, [], []);

        var existing = (await filingRepo.GetByFilerIdsAsync(featuredByCik.Values.ToList(), ct))
            .ToDictionary(f => (f.FilerId, f.Year, f.Quarter));

        var cutoff = DateTime.UtcNow.AddDays(-request.LookbackDays);
        var now = DateTime.UtcNow;

        var scanned = 0;
        var newFilings = 0;
        var updated = 0;
        var ciksToSync = new List<string>();

        // The cutoff is the REAL stop: page until the feed drops past the lookback
        // window, which guarantees full coverage regardless of filing volume. MaxPages
        // is only a runaway guard — track whether we actually reached the window's end
        // so a backstop-triggered truncation is logged, never silent.
        var coveredWindow = false;
        for (var page = 0; page < request.MaxPages; page++)
        {
            var rows = await fmp.GetInstitutional13FLatestFilingsAsync(page, PageLimit, ct);
            if (rows.Count == 0) { coveredWindow = true; break; } // feed exhausted — nothing older exists
            scanned += rows.Count;

            foreach (var row in rows)
            {
                if (!featuredByCik.TryGetValue(row.Cik, out var filerId)) continue;

                var year = row.PeriodDate.Year;
                var quarter = (row.PeriodDate.Month + 2) / 3;

                if (existing.TryGetValue((filerId, year, quarter), out var entity))
                {
                    if (entity.FilingDate == row.FilingDate
                        && entity.AcceptedDate == row.AcceptedDate
                        && entity.FormType == row.FormType) continue;

                    // Amendment (13F-HR/A) or corrected feed entry — restates the quarter.
                    entity.FilingDate = row.FilingDate;
                    entity.AcceptedDate = row.AcceptedDate;
                    entity.FormType = row.FormType;
                    entity.UpdatedAt = now;
                    filingRepo.Update(entity);
                    updated++;
                    ciksToSync.Add(row.Cik);
                }
                else
                {
                    var filing = new FilerFiling
                    {
                        Id = Guid.NewGuid(),
                        FilerId = filerId,
                        Year = year,
                        Quarter = quarter,
                        FilingDate = row.FilingDate,
                        AcceptedDate = row.AcceptedDate,
                        FormType = row.FormType,
                        CreatedAt = now,
                        UpdatedAt = now,
                    };
                    filingRepo.Add(filing);
                    existing[(filerId, year, quarter)] = filing;
                    newFilings++;
                    ciksToSync.Add(row.Cik);
                }
            }

            // Feed is newest-first: once a whole page is older than the lookback
            // window, everything after it is too — we've seen the entire window.
            var oldestAccepted = rows.Min(r => r.AcceptedDate ?? r.FilingDate);
            if (oldestAccepted.HasValue && oldestAccepted.Value < cutoff) { coveredWindow = true; break; }
        }

        if (newFilings > 0 || updated > 0)
            await filingRepo.SaveChangesAsync(ct);

        if (!coveredWindow)
            // Ran out of pages before reaching the cutoff — the newest MaxPages*100 filings
            // didn't span the lookback window (peak-season volume). A tracked filing beyond
            // that depth would be missed. Raise MaxPages or shorten the schedule interval.
            logger.LogWarning(
                "CheckNewFilings: TRUNCATED — hit MaxPages={MaxPages} ({Scanned} rows) before the {LookbackDays}-day cutoff. A tracked filing in the window may have been missed.",
                request.MaxPages, scanned, request.LookbackDays);

        logger.LogInformation(
            "CheckNewFilings: scanned {Scanned} feed rows — {New} new, {Updated} amended for tracked filers",
            scanned, newFilings, updated);

        var synced = new List<string>();
        var failed = new List<string>();
        if (request.TriggerSync)
        {
            foreach (var cik in ciksToSync.Distinct())
            {
                try
                {
                    await sender.Send(new ImportFilerSnapshotsCommand(cik, SyncMaxQuarters), ct);
                    synced.Add(cik);
                }
                catch (Exception ex)
                {
                    // One filer's failure must not block the rest; the next run retries
                    // (the filing row exists, but the resync is idempotent anyway).
                    logger.LogError(ex, "CheckNewFilings: resync failed for cik {Cik}", cik);
                    failed.Add(cik);
                }
            }
        }

        return new CheckNewFilingsResult(scanned, newFilings, updated, synced, failed);
    }
}
