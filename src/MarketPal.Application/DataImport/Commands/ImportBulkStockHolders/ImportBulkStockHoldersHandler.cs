using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.DataImport.Commands.ImportStockHolders;
using MediatR;
using Microsoft.Extensions.Logging;

namespace MarketPal.Application.DataImport.Commands.ImportBulkStockHolders;

public class ImportBulkStockHoldersHandler(
    IFilerHoldingRepository holdingRepo,
    IStockHolderRepository stockHolderRepo,
    IStockPositionsSummaryRepository summaryRepo,
    ISender sender,
    ILogger<ImportBulkStockHoldersHandler> logger)
    : IRequestHandler<ImportBulkStockHoldersCommand, ImportBulkStockHoldersResult>
{
    public async Task<ImportBulkStockHoldersResult> Handle(
        ImportBulkStockHoldersCommand request, CancellationToken ct)
    {
        var latest = await holdingRepo.GetGloballyLatestQuarterAsync(ct);
        if (latest is null)
        {
            logger.LogWarning("ImportBulkStockHolders: no curated 13F data yet — nothing to pre-warm");
            return new ImportBulkStockHoldersResult(0, 0, 0, 0, 0, 0, 0);
        }
        var (year, quarter) = latest.Value;

        var symbols = await holdingRepo.GetDistinctSymbolsForQuarterAsync(year, quarter, ct);

        var imported = 0;
        var skipped = 0;
        var empty = 0;
        var capped = 0;
        var holdersTotal = 0;
        var summariesRefreshed = 0;
        var processed = 0;

        foreach (var symbol in symbols)
        {
            if (request.MaxSymbols.HasValue && processed >= request.MaxSymbols.Value)
            {
                logger.LogWarning(
                    "ImportBulkStockHolders: MaxSymbols={MaxSymbols} reached — {Remaining} symbols left un-warmed",
                    request.MaxSymbols, symbols.Count - processed);
                break;
            }
            processed++;

            if (await stockHolderRepo.ExistsForQuarterAsync(symbol, year, quarter, ct))
            {
                // Holders cached, but heal a summary that failed during an FMP
                // outage (missing row or all-null marker) — 1 cheap call.
                var summary = await summaryRepo.GetAsync(symbol, year, quarter, ct);
                if (summary is null or { InvestorsHolding: null })
                {
                    try
                    {
                        var refresh = await sender.Send(
                            new ImportStockHoldersCommand(symbol, year, quarter, SummaryOnly: true), ct);
                        if (refresh.SummaryFound) summariesRefreshed++;
                    }
                    catch (Exception ex)
                    {
                        logger.LogError(ex, "ImportBulkStockHolders: summary refresh for {Symbol} failed", symbol);
                    }
                }
                skipped++;
                continue;
            }

            try
            {
                var result = await sender.Send(
                    new ImportStockHoldersCommand(symbol, year, quarter, request.MaxPagesPerSymbol), ct);

                if (result.HoldersImported == 0) empty++;
                else imported++;
                if (result.Truncated) capped++;
                holdersTotal += result.HoldersImported;
            }
            catch (Exception ex)
            {
                // One symbol must not sink the run; the lazy per-request import remains the fallback.
                logger.LogError(ex, "ImportBulkStockHolders: {Symbol} failed", symbol);
            }
        }

        logger.LogInformation(
            "ImportBulkStockHolders Q{Quarter} {Year}: {Imported} imported ({Holders} holders), {Skipped} already cached ({SummariesRefreshed} summaries healed), {Empty} empty, {Capped} page-capped of {Total} symbols",
            quarter, year, imported, holdersTotal, skipped, summariesRefreshed, empty, capped, symbols.Count);

        return new ImportBulkStockHoldersResult(symbols.Count, imported, skipped, empty, capped, holdersTotal, summariesRefreshed);
    }
}
