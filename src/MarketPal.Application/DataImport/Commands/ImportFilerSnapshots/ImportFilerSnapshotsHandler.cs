using System.Diagnostics;
using System.Globalization;
using MarketPal.Application.Common;
using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Common.Models.FmpClient;
using MarketPal.Domain.Investors;
using MediatR;
using Microsoft.Extensions.Logging;

namespace MarketPal.Application.DataImport.Commands.ImportFilerSnapshots;

public class ImportFilerSnapshotsHandler(
    IFmpClient fmp,
    IFilerRepository filerRepo,
    IFilerHoldingRepository holdingRepo,
    IFilerSectorRepository sectorRepo,
    IFilerPerformanceRepository performanceRepo,
    IFilerPerformancePointRepository performancePointRepo,
    IFilerFilingRepository filingRepo,
    IStockRepository stockRepo,
    SymbolChangeResolver symbolChangeResolver,
    ILogger<ImportFilerSnapshotsHandler> logger)
    : IRequestHandler<ImportFilerSnapshotsCommand, ImportFilerSnapshotsResult>
{
    public async Task<ImportFilerSnapshotsResult> Handle(ImportFilerSnapshotsCommand request, CancellationToken ct)
    {
        logger.LogInformation("ImportFilerSnapshots started — Cik={Cik}, MaxQuarters={MaxQuarters}",
            request.Cik, request.MaxQuarters);
        var stopwatch = Stopwatch.StartNew();

        var filer = await filerRepo.GetTrackedByCikAsync(request.Cik, ct);
        if (filer is null)
        {
            filer = CreatePlaceholderFiler(request.Cik);
            filerRepo.Add(filer);
            await filerRepo.SaveChangesAsync(ct);
            logger.LogInformation("Created placeholder Filer for unknown CIK={Cik} — next /list sync will populate Name", request.Cik);
        }

        await symbolChangeResolver.LoadAsync(ct);

        var dates = await fmp.GetInstitutional13FDatesAsync(request.Cik, ct);
        var quarters = dates.Take(request.MaxQuarters).ToList();
        if (quarters.Count == 0)
        {
            stopwatch.Stop();
            await MarkSyncStatusAsync(filer, "partial", ct);
            logger.LogWarning("ImportFilerSnapshots — no quarters returned for Cik={Cik}", request.Cik);
            return new ImportFilerSnapshotsResult(true, 0, 0, 0, 0, 0, 0, false, stopwatch.ElapsedMilliseconds);
        }

        // Record a filing event for EVERY quarter the filer ever reported (the full
        // dates list, not the MaxQuarters-truncated holdings window) so the "just
        // filed" strip has complete history. Real FilingDate is null here — the
        // daily CheckNewFilings job enriches recent quarters with it when caught live.
        await SyncFilingsAsync(filer.Id, dates, ct);

        var holdingsInserted = 0;
        var holdingsUpdated = 0;
        var holdingsMarkedSoldOut = 0;
        var sectorsInserted = 0;
        var sectorsUpdated = 0;

        foreach (var quarter in quarters)
        {
            if (quarter.Date is null)
            {
                logger.LogWarning("Skipping quarter {Year} Q{Quarter} for Cik={Cik} — missing date", quarter.Year, quarter.Quarter, request.Cik);
                continue;
            }

            var dateOnly = DateOnly.FromDateTime(quarter.Date.Value);

            var holdingStats = await SyncHoldingsAsync(filer, quarter.Year, quarter.Quarter, dateOnly, ct);
            holdingsInserted += holdingStats.Inserted;
            holdingsUpdated += holdingStats.Updated;
            holdingsMarkedSoldOut += holdingStats.MarkedSoldOut;

            var sectorStats = await SyncSectorsAsync(filer.Id, request.Cik, quarter.Year, quarter.Quarter, ct);
            sectorsInserted += sectorStats.Inserted;
            sectorsUpdated += sectorStats.Updated;
        }

        var perfSynced = await SyncPerformanceAsync(filer.Cik, ct);

        var trackedFiler = await filerRepo.GetTrackedByCikAsync(filer.Cik, ct);
        if (trackedFiler is not null)
        {
            var now = DateTime.UtcNow;
            trackedFiler.LastSyncedAt = now;
            trackedFiler.LatestSyncStatus = "ok";
            trackedFiler.UpdatedAt = now;
            await filerRepo.SaveChangesAsync(ct);
        }

        stopwatch.Stop();
        logger.LogInformation(
            "ImportFilerSnapshots completed for Cik={Cik} in {ElapsedMs}ms — quarters: {Quarters}, holdings: +{Inserted}/~{Updated}/sold-out:{SoldOut}, sectors: +{SecIns}/~{SecUpd}, perf: {Perf}",
            request.Cik, stopwatch.ElapsedMilliseconds, quarters.Count,
            holdingsInserted, holdingsUpdated, holdingsMarkedSoldOut,
            sectorsInserted, sectorsUpdated, perfSynced ? "synced" : "skipped");

        return new ImportFilerSnapshotsResult(
            true, quarters.Count,
            holdingsInserted, holdingsUpdated, holdingsMarkedSoldOut,
            sectorsInserted, sectorsUpdated,
            perfSynced, stopwatch.ElapsedMilliseconds);
    }

    private async Task<(int Inserted, int Updated, int MarkedSoldOut)> SyncHoldingsAsync(
        Filer filer, int year, int quarter, DateOnly date, CancellationToken ct)
    {
        var filerId = filer.Id;
        var fmpHoldings = await fmp.GetInstitutional13FPortfolioHoldingsAsync(filer.Cik, date, ct);
        if (fmpHoldings.Count == 0) return (0, 0, 0);

        var dedup = fmpHoldings
            .GroupBy(h => (h.Cusip, h.PutCallShare))
            .Select(g => g.OrderByDescending(h => h.ValueUsd).First())
            .ToList();

        var symbols = dedup
            .Where(h => !string.IsNullOrWhiteSpace(h.Symbol))
            .Select(h => symbolChangeResolver.ResolveCurrent(h.Symbol))
            .Distinct()
            .ToList();

        var tickerMap = symbols.Count == 0
            ? new Dictionary<string, Guid>()
            : await stockRepo.GetTickerIdMapAsync(symbols, ct);

        // CUSIP fallback: immutable across ticker renames, so it links holdings whose
        // symbol has since changed (e.g. ZI→GTM) and no longer matches a stock ticker.
        var cusips = dedup.Select(h => h.Cusip).Where(c => !string.IsNullOrWhiteSpace(c)).Distinct().ToList();
        var cusipMap = cusips.Count == 0
            ? new Dictionary<string, Guid>()
            : await stockRepo.GetCusipIdMapAsync(cusips, ct);

        var existing = await holdingRepo.GetExistingKeyMapAsync(filerId, year, quarter, ct);

        var inserted = 0;
        var updated = 0;
        var now = DateTime.UtcNow;
        var toAdd = new List<FilerHolding>();
        var toUpdate = new List<FilerHolding>();
        var keptKeys = new List<(string Cusip, string PutCallShare)>();

        foreach (var src in dedup)
        {
            var key = (src.Cusip, src.PutCallShare);
            keptKeys.Add(key);

            var stockId = ResolveStockId(src.Symbol, src.Cusip, tickerMap, cusipMap);

            if (existing.TryGetValue(key, out var existingMeta))
            {
                var entity = new FilerHolding
                {
                    Id = existingMeta.Id,
                    FilerId = filerId,
                    Year = year,
                    Quarter = quarter,
                    Cusip = src.Cusip,
                    PutCallShare = src.PutCallShare,
                    NameOfIssuer = src.SecurityName,
                    CreatedAt = existingMeta.CreatedAt
                };
                ApplyHolding(entity, src, stockId, now);
                toUpdate.Add(entity);
                updated++;
            }
            else
            {
                var entity = new FilerHolding
                {
                    Id = Guid.NewGuid(),
                    FilerId = filerId,
                    Year = year,
                    Quarter = quarter,
                    Cusip = src.Cusip,
                    PutCallShare = src.PutCallShare,
                    NameOfIssuer = src.SecurityName,
                    CreatedAt = now
                };
                ApplyHolding(entity, src, stockId, now);
                toAdd.Add(entity);
                inserted++;
            }
        }

        if (toAdd.Count > 0)
        {
            holdingRepo.AddRange(toAdd);
        }
        if (toUpdate.Count > 0)
        {
            holdingRepo.UpdateRange(toUpdate);
        }
        if (toAdd.Count > 0 || toUpdate.Count > 0)
        {
            await holdingRepo.SaveChangesAsync(ct);
            holdingRepo.ClearChangeTracker();
        }

        var markedSoldOut = await holdingRepo.MarkMissingAsSoldOutAsync(filerId, year, quarter, keptKeys, ct);

        var nullActionCount = toAdd.Count(h => h.Action is null) + toUpdate.Count(h => h.Action is null);
        if (nullActionCount > 0)
        {
            logger.LogWarning(
                "Filer {FilerId} {Year} Q{Quarter}: {Count} holdings have null Action (FMP missing isNew/isSoldOut/sharesDelta)",
                filerId, year, quarter, nullActionCount);
        }

        return (inserted, updated, markedSoldOut);
    }

    private async Task<(int Inserted, int Updated)> SyncSectorsAsync(
        Guid filerId, string cik, int year, int quarter, CancellationToken ct)
    {
        var sectors = await fmp.GetInstitutional13FSectorsAsync(cik, year, quarter, ct);
        if (sectors.Count == 0) return (0, 0);

        var existing = await sectorRepo.GetExistingKeyMapAsync(filerId, year, quarter, ct);

        var inserted = 0;
        var updated = 0;
        var now = DateTime.UtcNow;
        var toAdd = new List<FilerSector>();
        var toUpdate = new List<FilerSector>();

        foreach (var src in sectors)
        {
            if (existing.TryGetValue(src.IndustryTitle, out var meta))
            {
                var entity = new FilerSector
                {
                    Id = meta.Id,
                    FilerId = filerId,
                    Year = year,
                    Quarter = quarter,
                    IndustryTitle = src.IndustryTitle,
                    CreatedAt = meta.CreatedAt
                };
                ApplySector(entity, src, now);
                toUpdate.Add(entity);
                updated++;
            }
            else
            {
                var entity = new FilerSector
                {
                    Id = Guid.NewGuid(),
                    FilerId = filerId,
                    Year = year,
                    Quarter = quarter,
                    IndustryTitle = src.IndustryTitle,
                    CreatedAt = now
                };
                ApplySector(entity, src, now);
                toAdd.Add(entity);
                inserted++;
            }
        }

        if (toAdd.Count > 0) sectorRepo.AddRange(toAdd);
        if (toUpdate.Count > 0) sectorRepo.UpdateRange(toUpdate);
        await sectorRepo.SaveChangesAsync(ct);
        sectorRepo.ClearChangeTracker();

        return (inserted, updated);
    }

    private async Task<bool> SyncPerformanceAsync(string cik, CancellationToken ct)
    {
        var perf = await fmp.GetInstitutional13FPerformanceAsync(cik, ct);
        if (perf is null) return false;

        var trackedFiler = await filerRepo.GetTrackedByCikAsync(cik, ct);
        if (trackedFiler is null) return false;

        var entity = await performanceRepo.GetTrackedByFilerIdAsync(trackedFiler.Id, ct);
        var now = DateTime.UtcNow;

        if (entity is null)
        {
            entity = new FilerPerformance
            {
                Id = Guid.NewGuid(),
                FilerId = trackedFiler.Id,
                CreatedAt = now
            };
            performanceRepo.Add(entity);
        }

        ApplyPerformance(entity, perf, now);

        DateTime? filingDate = perf.LastFilingDate.HasValue
            ? DateTime.SpecifyKind(perf.LastFilingDate.Value, DateTimeKind.Utc)
            : null;
        var lastQuarter = filingDate.HasValue
            ? FormatQuarterLabel(filingDate.Value)
            : null;

        trackedFiler.AssetsUnderManagement = perf.PortfolioSize > 0 ? perf.PortfolioSize : null;
        trackedFiler.LastQuarter = lastQuarter;
        trackedFiler.UpdatedAt = now;

        UpsertPerformancePoints(trackedFiler.Id, perf.Points, await performancePointRepo.GetByFilerIdAsync(trackedFiler.Id, ct), now);

        await performanceRepo.SaveChangesAsync(ct);
        return true;
    }

    /// <summary>
    /// Mirrors FMP's per-quarter performance history onto investors.performance_points.
    /// ~30 filers × ~60 quarters keeps this small enough for entity-level upserts.
    /// </summary>
    private async Task SyncFilingsAsync(Guid filerId, List<FmpInstitutional13FDateData> dates, CancellationToken ct)
    {
        var existing = (await filingRepo.GetByFilerIdAsync(filerId, ct))
            .Select(f => (f.Year, f.Quarter))
            .ToHashSet();

        var now = DateTime.UtcNow;
        var added = 0;

        foreach (var date in dates)
        {
            // Insert-only: never overwrite a row the live CheckNewFilings job may
            // have enriched with a real FilingDate/AcceptedDate/FormType.
            if (!existing.Add((date.Year, date.Quarter))) continue;

            filingRepo.Add(new FilerFiling
            {
                Id = Guid.NewGuid(),
                FilerId = filerId,
                Year = date.Year,
                Quarter = date.Quarter,
                FormType = "13F-HR",
                CreatedAt = now,
                UpdatedAt = now,
            });
            added++;
        }

        if (added > 0)
            await filingRepo.SaveChangesAsync(ct);
    }

    private void UpsertPerformancePoints(
        Guid filerId,
        List<FmpInstitutional13FPerformancePointData> points,
        List<FilerPerformancePoint> existing,
        DateTime now)
    {
        var existingByQuarter = existing.ToDictionary(p => (p.Year, p.Quarter));

        foreach (var point in points)
        {
            var year = point.Date.Year;
            var quarter = (point.Date.Month + 2) / 3;

            if (existingByQuarter.TryGetValue((year, quarter), out var entity))
            {
                if (entity.ReturnPct == point.ReturnPct
                    && entity.VsSpyPct == point.VsSpyPct
                    && entity.MarketValue == point.MarketValue) continue;
                entity.ReturnPct = point.ReturnPct;
                entity.VsSpyPct = point.VsSpyPct;
                entity.MarketValue = point.MarketValue;
                entity.UpdatedAt = now;
                performancePointRepo.Update(entity);
            }
            else
            {
                performancePointRepo.Add(new FilerPerformancePoint
                {
                    Id = Guid.NewGuid(),
                    FilerId = filerId,
                    Year = year,
                    Quarter = quarter,
                    ReturnPct = point.ReturnPct,
                    VsSpyPct = point.VsSpyPct,
                    MarketValue = point.MarketValue,
                    CreatedAt = now,
                    UpdatedAt = now,
                });
            }
        }
    }

    private async Task MarkSyncStatusAsync(Filer filer, string status, CancellationToken ct)
    {
        var trackedFiler = await filerRepo.GetTrackedByCikAsync(filer.Cik, ct);
        if (trackedFiler is null) return;

        var now = DateTime.UtcNow;
        trackedFiler.LatestSyncStatus = status;
        trackedFiler.LastSyncedAt = now;
        trackedFiler.UpdatedAt = now;
        await filerRepo.SaveChangesAsync(ct);
    }

    private static Filer CreatePlaceholderFiler(string cik)
    {
        var now = DateTime.UtcNow;
        var slug = SlugUtility.Slugify($"cik-{cik}");
        return new Filer
        {
            Id = Guid.NewGuid(),
            Cik = cik,
            Slug = slug,
            Name = $"Unknown filer ({cik})",
            IsFeatured = false,
            IsActive = true,
            CreatedAt = now,
            UpdatedAt = now
        };
    }

    private Guid? ResolveStockId(
        string symbol, string cusip,
        Dictionary<string, Guid> tickerMap, Dictionary<string, Guid> cusipMap)
    {
        // Prefer the (rename-resolved) ticker; fall back to CUSIP, which survives renames.
        if (!string.IsNullOrWhiteSpace(symbol))
        {
            var resolved = symbolChangeResolver.ResolveCurrent(symbol);
            if (tickerMap.TryGetValue(resolved, out var byTicker)) return byTicker;
        }

        return !string.IsNullOrWhiteSpace(cusip) && cusipMap.TryGetValue(cusip, out var byCusip)
            ? byCusip
            : null;
    }

    private static void ApplyHolding(
        FilerHolding target,
        FmpInstitutional13FPortfolioHoldingData src,
        Guid? stockId,
        DateTime now)
    {
        target.Symbol = string.IsNullOrWhiteSpace(src.Symbol) ? null : src.Symbol;
        target.StockId = stockId;
        target.NameOfIssuer = src.SecurityName;
        target.Shares = src.Shares;
        target.ValueUsd = src.ValueUsd;
        target.WeightPct = src.WeightPct;
        target.LastWeightPct = src.LastWeightPct;
        target.ChangeInWeightPct = src.ChangeInWeightPct;
        target.IsNew = src.IsNew;
        target.IsSoldOut = src.IsSoldOut;
        target.FirstAddedQuarter = src.FirstAdded.HasValue ? FormatQuarterLabel(src.FirstAdded.Value) : null;
        target.HoldingPeriodQuarters = src.HoldingPeriodQuarters;
        target.OwnershipPct = src.OwnershipPct;
        target.ChangeInOwnershipPct = src.ChangeInOwnershipPct;
        target.AvgPricePaid = src.AvgPricePaid;
        target.QuarterEndPrice = src.QuarterEndPrice;
        target.SharesDelta = src.SharesDelta;
        target.Action = ClassifyAction(src.IsNew, src.IsSoldOut, src.SharesDelta);
        target.UpdatedAt = now;
    }

    private static void ApplySector(
        FilerSector target,
        FmpInstitutional13FSectorData src,
        DateTime now)
    {
        target.Weight = src.Weight;
        target.LastWeight = src.LastWeight;
        target.ChangeInWeight = src.ChangeInWeight;
        target.Performance = src.Performance;
        target.UpdatedAt = now;
    }

    private static void ApplyPerformance(
        FilerPerformance target,
        FmpInstitutional13FPerformanceData src,
        DateTime now)
    {
        target.MarketValue = src.PortfolioSize > 0 ? src.PortfolioSize : null;
        target.PositionsCount = src.PositionsCount > 0 ? src.PositionsCount : null;
        target.AverageHoldingPeriodQuarters = src.AverageHoldingPeriodQuarters;
        target.Turnover = src.Turnover;
        target.Performance1Year = src.Performance1Year;
        target.Performance3Year = src.Performance3Year;
        target.Performance5Year = src.Performance5Year;
        target.PerformanceSinceInception = src.PerformanceSinceInception;
        target.PerfVsSpy1Year = src.PerfVsSpy1Year;
        target.PerfVsSpy3Year = src.PerfVsSpy3Year;
        target.PerfVsSpy5Year = src.PerfVsSpy5Year;
        target.PerfVsSpySinceInception = src.PerfVsSpySinceInception;
        target.LastFilingDate = src.LastFilingDate.HasValue
            ? DateTime.SpecifyKind(src.LastFilingDate.Value, DateTimeKind.Utc)
            : null;
        target.LastQuarter = target.LastFilingDate.HasValue
            ? FormatQuarterLabel(target.LastFilingDate.Value)
            : null;
        target.UpdatedAt = now;
    }

    private static string? ClassifyAction(bool? isNew, bool? isSoldOut, decimal? sharesDelta)
    {
        if (isNew == true) return "new";
        if (isSoldOut == true) return "sold-out";
        if (sharesDelta is null) return null;
        if (sharesDelta > 0) return "add";
        if (sharesDelta < 0) return "reduce";
        return "hold";
    }

    private static string FormatQuarterLabel(DateTime date)
    {
        var quarter = (date.Month - 1) / 3 + 1;
        return $"Q{quarter} {date.Year}";
    }

    private static string FormatQuarterLabel(DateOnly date)
    {
        var quarter = (date.Month - 1) / 3 + 1;
        return $"Q{quarter} {date.Year}";
    }
}
