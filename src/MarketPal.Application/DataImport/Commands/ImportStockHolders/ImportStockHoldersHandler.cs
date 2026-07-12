using MarketPal.Application.Common.Interfaces;
using MarketPal.Domain.Investors;
using MediatR;
using Microsoft.Extensions.Logging;

namespace MarketPal.Application.DataImport.Commands.ImportStockHolders;

public class ImportStockHoldersHandler(
    IFmpClient fmp,
    IStockRepository stockRepo,
    IStockHolderRepository holderRepo,
    IStockPositionsSummaryRepository summaryRepo,
    ILogger<ImportStockHoldersHandler> logger)
    : IRequestHandler<ImportStockHoldersCommand, ImportStockHoldersResult>
{
    private const int PageSize = 100;
    private const int InsertBatchSize = 2000;

    public async Task<ImportStockHoldersResult> Handle(ImportStockHoldersCommand request, CancellationToken ct)
    {
        var symbol = request.Symbol.Trim().ToUpperInvariant();
        var now = DateTime.UtcNow;

        var stockIdMap = await stockRepo.GetTickerIdMapAsync([symbol], ct);
        Guid? stockId = stockIdMap.TryGetValue(symbol, out var id) ? id : null;

        if (request.SummaryOnly)
        {
            var summaryOnly = await fmp.GetStockPositionsSummaryAsync(symbol, request.Year, request.Quarter, ct);
            if (summaryOnly is not null)
                await UpsertSummaryAsync(symbol, stockId, request.Year, request.Quarter, summaryOnly, now, ct);
            return new ImportStockHoldersResult(0, false, summaryOnly is not null);
        }

        // Collect all pages first — persist only after we know FMP had data, so a
        // transient FMP failure can't wipe an already-imported quarter.
        var holders = new List<StockHolder>();
        var seenKeys = new HashSet<(string Cik, string Cusip, string PutCallShare)>();
        var truncated = false;

        for (var page = 0; page < request.MaxPages; page++)
        {
            var rows = await fmp.GetStockInstitutionalHoldersAsync(
                symbol, request.Year, request.Quarter, page, PageSize, ct);
            if (rows.Count == 0) break;

            foreach (var r in rows)
            {
                // The feed can repeat a (cik, cusip, leg) across page boundaries; keep the first.
                if (!seenKeys.Add((r.Cik, r.Cusip, r.PutCallShare))) continue;

                holders.Add(new StockHolder
                {
                    Id = Guid.NewGuid(),
                    Symbol = symbol,
                    StockId = stockId,
                    Year = request.Year,
                    Quarter = request.Quarter,
                    Cik = r.Cik,
                    InvestorName = r.InvestorName,
                    Cusip = r.Cusip,
                    PutCallShare = r.PutCallShare,
                    Shares = r.Shares,
                    SharesDelta = r.SharesDelta,
                    ValueUsd = r.ValueUsd,
                    WeightPct = r.WeightPct,
                    ChangeInWeightPct = r.ChangeInWeightPct,
                    IsNew = r.IsNew,
                    IsSoldOut = r.IsSoldOut,
                    OwnershipPct = r.OwnershipPct,
                    AvgPricePaid = r.AvgPricePaid,
                    QuarterEndPrice = r.QuarterEndPrice,
                    CreatedAt = now,
                    UpdatedAt = now,
                });
            }

            if (rows.Count < PageSize) break;
            if (page == request.MaxPages - 1)
            {
                truncated = true;
                logger.LogWarning(
                    "ImportStockHolders {Symbol} Q{Quarter} {Year}: hit MaxPages={MaxPages} — holder list truncated at {Count}",
                    symbol, request.Quarter, request.Year, request.MaxPages, holders.Count);
            }
        }

        var summary = await fmp.GetStockPositionsSummaryAsync(symbol, request.Year, request.Quarter, ct);

        if (holders.Count > 0)
        {
            await holderRepo.DeleteForQuarterAsync(symbol, request.Year, request.Quarter, ct);

            for (var i = 0; i < holders.Count; i += InsertBatchSize)
            {
                holderRepo.AddRange(holders.Skip(i).Take(InsertBatchSize).ToList());
                await holderRepo.SaveChangesAsync(ct);
                holderRepo.ClearChangeTracker();
            }
        }

        // Always write the summary row — with all-null metrics when FMP had nothing —
        // so it doubles as a "checked, no data" marker and page views don't re-trigger
        // the FMP fetch for empty quarters. A later re-import overwrites the marker.
        await UpsertSummaryAsync(symbol, stockId, request.Year, request.Quarter, summary, now, ct);

        logger.LogInformation(
            "ImportStockHolders {Symbol} Q{Quarter} {Year}: {Count} holders, summary={Summary}, truncated={Truncated}",
            symbol, request.Quarter, request.Year, holders.Count, summary is not null, truncated);

        return new ImportStockHoldersResult(holders.Count, truncated, summary is not null);
    }

    private async Task UpsertSummaryAsync(
        string symbol, Guid? stockId, int year, int quarter,
        Common.Models.FmpClient.FmpStockPositionsSummaryData? src, DateTime now, CancellationToken ct)
    {
        var entity = await summaryRepo.GetAsync(symbol, year, quarter, ct);
        if (entity is null)
        {
            entity = new StockPositionsSummary
            {
                Id = Guid.NewGuid(),
                Symbol = symbol,
                StockId = stockId,
                Year = year,
                Quarter = quarter,
                CreatedAt = now,
            };
            summaryRepo.Add(entity);
        }

        entity.InvestorsHolding = src?.InvestorsHolding;
        entity.InvestorsHoldingChange = src?.InvestorsHoldingChange;
        entity.NumberOf13FShares = src?.NumberOf13FShares;
        entity.TotalInvested = src?.TotalInvested;
        entity.OwnershipPercent = src?.OwnershipPercent;
        entity.NewPositions = src?.NewPositions;
        entity.IncreasedPositions = src?.IncreasedPositions;
        entity.ClosedPositions = src?.ClosedPositions;
        entity.ReducedPositions = src?.ReducedPositions;
        entity.TotalCalls = src?.TotalCalls;
        entity.TotalPuts = src?.TotalPuts;
        entity.PutCallRatio = src?.PutCallRatio;
        entity.UpdatedAt = now;

        await summaryRepo.SaveChangesAsync(ct);
    }
}
