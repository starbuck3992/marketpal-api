using System.Diagnostics;
using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Common.Models.FmpClient;
using MarketPal.Domain.Notable;
using MediatR;
using Microsoft.Extensions.Logging;

namespace MarketPal.Application.DataImport.Commands.ImportNotableInvestors;

public class ImportNotableInvestorsHandler(
    IFmpClient fmp,
    INotableInvestorRepository notableRepo,
    IInvestorPortfolioRepository portfolioRepo,
    IInvestorSectorRepository sectorRepo,
    IInvestorPerformanceRepository performanceRepo,
    IStockRepository stockRepo,
    ILogger<ImportNotableInvestorsHandler> logger)
    : IRequestHandler<ImportNotableInvestorsCommand>
{
    public async Task Handle(ImportNotableInvestorsCommand request, CancellationToken ct)
    {
        logger.LogInformation("ImportNotableInvestors started — Cik={Cik}, MaxQuarters={MaxQuarters}",
            request.Cik ?? "<all>", request.MaxQuarters);
        var stopwatch = Stopwatch.StartNew();

        var candidates = await notableRepo.GetActiveAsync(ct);
        if (!string.IsNullOrWhiteSpace(request.Cik))
        {
            candidates = candidates.Where(c => c.Cik == request.Cik).ToList();
        }

        if (candidates.Count == 0)
        {
            logger.LogWarning("No active notable investors matched — Cik={Cik}", request.Cik ?? "<all>");
            return;
        }

        var processed = 0;
        var failed = 0;

        foreach (var candidate in candidates)
        {
            try
            {
                var investor = await notableRepo.GetByIdAsync(candidate.Id, ct);
                if (investor is null) continue;

                await SyncInvestorAsync(investor, request.MaxQuarters, ct);
                processed++;
            }
            catch (Exception ex)
            {
                failed++;
                logger.LogError(ex, "Failed to sync investor {Cik} ({Name})", candidate.Cik, candidate.Name);
            }
            finally
            {
                notableRepo.ClearChangeTracker();
            }
        }

        stopwatch.Stop();
        logger.LogInformation("ImportNotableInvestors completed in {ElapsedMs}ms — processed: {Processed}, failed: {Failed}",
            stopwatch.ElapsedMilliseconds, processed, failed);
    }

    private async Task SyncInvestorAsync(NotableInvestor investor, int maxQuarters, CancellationToken ct)
    {
        var dates = await fmp.GetInstitutional13FDatesAsync(investor.Cik, ct);
        var quarters = dates.Take(maxQuarters).ToList();

        var positionsInserted = 0;
        var positionsUpdated = 0;
        var sectorsInserted = 0;
        var sectorsUpdated = 0;

        foreach (var date in quarters)
        {
            var positionStats = await SyncPortfolioAsync(investor, date.Year, date.Quarter, ct);
            positionsInserted += positionStats.Inserted;
            positionsUpdated += positionStats.Updated;

            var sectorStats = await SyncSectorsAsync(investor.Id, investor.Cik, date.Year, date.Quarter, ct);
            sectorsInserted += sectorStats.Inserted;
            sectorsUpdated += sectorStats.Updated;
        }

        var perfSynced = await SyncPerformanceAsync(investor, ct);

        investor.LastSyncedAt = DateTime.UtcNow;
        await notableRepo.SaveChangesAsync(ct);

        logger.LogInformation(
            "Synced {Cik} ({Name}) — quarters: {Quarters}, positions: +{PositionsInserted}/~{PositionsUpdated}, sectors: +{SectorsInserted}/~{SectorsUpdated}, perf: {Perf}",
            investor.Cik, investor.Name, quarters.Count,
            positionsInserted, positionsUpdated,
            sectorsInserted, sectorsUpdated,
            perfSynced ? "synced" : "skipped");
    }

    private async Task<(int Inserted, int Updated)> SyncPortfolioAsync(
        NotableInvestor investor, int year, int quarter, CancellationToken ct)
    {
        var portfolio = await fmp.GetInstitutional13FPortfolioAsync(investor.Cik, year, quarter, ct);
        if (portfolio is null || portfolio.Positions.Count == 0) return (0, 0);

        // FMP can report the same CUSIP twice per filing when the fund holds both common stock
        // and options on the same security. The unique key doesn't include PutCallShare, so we
        // collapse to one row per CUSIP and keep the largest by value (typically the common position).
        var positions = portfolio.Positions
            .GroupBy(p => p.Cusip)
            .Select(g => g.OrderByDescending(p => p.ValueUsd).First())
            .ToList();

        var existing = await portfolioRepo.GetByInvestorAndQuarterAsync(investor.Id, year, quarter, ct);
        var existingByCusip = existing.ToDictionary(p => p.Cusip);

        var cusips = positions.Select(p => p.Cusip).ToList();
        var symbols = positions
            .Where(p => !string.IsNullOrWhiteSpace(p.Symbol))
            .Select(p => p.Symbol!)
            .Distinct()
            .ToList();

        var cusipMap = await stockRepo.GetCusipIdMapAsync(cusips, ct);
        var tickerMap = await stockRepo.GetTickerIdMapAsync(symbols, ct);

        var inserted = 0;
        var updated = 0;
        var now = DateTime.UtcNow;

        foreach (var position in positions)
        {
            var stockId = ResolveStockId(position, cusipMap, tickerMap);

            if (existingByCusip.TryGetValue(position.Cusip, out var entity))
            {
                updated++;
            }
            else
            {
                entity = NewPosition(investor.Id, year, quarter, position, now);
                portfolioRepo.Add(entity);
                inserted++;
            }

            ApplyPosition(entity, position, stockId, now);
        }

        await portfolioRepo.SaveChangesAsync(ct);
        return (inserted, updated);
    }

    private async Task<(int Inserted, int Updated)> SyncSectorsAsync(
        Guid notableInvestorId, string cik, int year, int quarter, CancellationToken ct)
    {
        var sectors = await fmp.GetInstitutional13FSectorsAsync(cik, year, quarter, ct);
        if (sectors.Count == 0) return (0, 0);

        var existing = await sectorRepo.GetByInvestorAndQuarterAsync(notableInvestorId, year, quarter, ct);
        var existingByTitle = existing.ToDictionary(s => s.IndustryTitle);

        var inserted = 0;
        var updated = 0;
        var now = DateTime.UtcNow;

        foreach (var sector in sectors)
        {
            if (existingByTitle.TryGetValue(sector.IndustryTitle, out var entity))
            {
                updated++;
            }
            else
            {
                entity = NewSector(notableInvestorId, year, quarter, sector.IndustryTitle, now);
                sectorRepo.Add(entity);
                inserted++;
            }

            ApplySector(entity, sector, now);
        }

        await sectorRepo.SaveChangesAsync(ct);
        return (inserted, updated);
    }

    private async Task<bool> SyncPerformanceAsync(NotableInvestor investor, CancellationToken ct)
    {
        var perf = await fmp.GetInstitutional13FPerformanceAsync(investor.Cik, ct);
        if (perf is null) return false;

        var entity = await performanceRepo.GetByInvestorIdAsync(investor.Id, ct);
        var now = DateTime.UtcNow;

        if (entity is null)
        {
            entity = NewPerformance(investor.Id, now);
            performanceRepo.Add(entity);
        }

        ApplyPerformance(entity, perf, now);

        await performanceRepo.SaveChangesAsync(ct);
        return true;
    }

    private static Guid? ResolveStockId(
        FmpInstitutional13FPortfolioPositionData position,
        Dictionary<string, Guid> cusipMap,
        Dictionary<string, Guid> tickerMap)
    {
        if (cusipMap.TryGetValue(position.Cusip, out var byCusip))
        {
            return byCusip;
        }

        if (!string.IsNullOrWhiteSpace(position.Symbol)
            && tickerMap.TryGetValue(position.Symbol.ToUpper(), out var byTicker))
        {
            return byTicker;
        }

        return null;
    }

    private static InvestorPortfolio NewPosition(
        Guid investorId, int year, int quarter,
        FmpInstitutional13FPortfolioPositionData source, DateTime now)
    {
        return new InvestorPortfolio
        {
            Id = Guid.NewGuid(),
            NotableInvestorId = investorId,
            Year = year,
            Quarter = quarter,
            Cusip = source.Cusip,
            NameOfIssuer = source.NameOfIssuer,
            CreatedAt = now
        };
    }

    private static void ApplyPosition(
        InvestorPortfolio target,
        FmpInstitutional13FPortfolioPositionData source,
        Guid? stockId,
        DateTime now)
    {
        target.Symbol = source.Symbol;
        target.StockId = stockId;
        target.NameOfIssuer = source.NameOfIssuer;
        target.Shares = source.Shares;
        target.ValueUsd = source.ValueUsd;
        target.PutCallShare = source.PutCallShare;
        target.WeightPct = source.WeightPct;
        target.ChangeQoQPct = source.ChangeQoQPct;
        target.IsNew = source.IsNew;
        target.IsSoldOut = source.IsSoldOut;
        target.FirstAddedQuarter = source.FirstAddedQuarter;
        target.UpdatedAt = now;
    }

    private static InvestorSector NewSector(
        Guid investorId, int year, int quarter, string industryTitle, DateTime now)
    {
        return new InvestorSector
        {
            Id = Guid.NewGuid(),
            NotableInvestorId = investorId,
            Year = year,
            Quarter = quarter,
            IndustryTitle = industryTitle,
            CreatedAt = now
        };
    }

    private static void ApplySector(
        InvestorSector target,
        FmpInstitutional13FSectorData source,
        DateTime now)
    {
        target.Weight = source.Weight;
        target.LastWeight = source.LastWeight;
        target.ChangeInWeight = source.ChangeInWeight;
        target.Performance = source.Performance;
        target.UpdatedAt = now;
    }

    private static InvestorPerformance NewPerformance(Guid investorId, DateTime now)
    {
        return new InvestorPerformance
        {
            Id = Guid.NewGuid(),
            NotableInvestorId = investorId,
            CreatedAt = now
        };
    }

    private static void ApplyPerformance(
        InvestorPerformance target,
        FmpInstitutional13FPerformanceData source,
        DateTime now)
    {
        target.PortfolioSize = source.PortfolioSize;
        target.PositionsCount = source.PositionsCount;
        target.AverageHoldingPeriodQuarters = source.AverageHoldingPeriodQuarters;
        target.Turnover = source.Turnover;
        target.Performance1Year = source.Performance1Year;
        target.Performance3Year = source.Performance3Year;
        target.Performance5Year = source.Performance5Year;
        target.PerformanceSinceInception = source.PerformanceSinceInception;
        target.PerfVsSpy1Year = source.PerfVsSpy1Year;
        target.PerfVsSpy3Year = source.PerfVsSpy3Year;
        target.PerfVsSpy5Year = source.PerfVsSpy5Year;
        target.PerfVsSpySinceInception = source.PerfVsSpySinceInception;
        DateTime? filingDate = source.LastFilingDate.HasValue
            ? DateTime.SpecifyKind(source.LastFilingDate.Value, DateTimeKind.Utc)
            : null;
        target.LastFilingDate = filingDate;
        target.LastQuarter = filingDate.HasValue
            ? $"Q{(filingDate.Value.Month - 1) / 3 + 1} {filingDate.Value.Year}"
            : null;
        target.UpdatedAt = now;
    }
}
