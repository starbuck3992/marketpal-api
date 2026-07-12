using MarketPal.Application.Common;
using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.DataImport.Commands.ImportStockHolders;
using MarketPal.Application.Investors.Dtos;
using MediatR;

namespace MarketPal.Application.Investors.Queries.GetStockAllInstitutionsHistory;

public class GetStockAllInstitutionsHistoryHandler(
    IStockRepository stockRepo,
    IImportStateRepository importStateRepo,
    IStockPositionsSummaryRepository summaryRepo,
    IFilerHoldingRepository holdingRepo,
    ISender sender)
    : IRequestHandler<GetStockAllInstitutionsHistoryQuery, StockInvestorsHistoryDto?>
{
    // How far back the trend goes (5 years). Old quarters are 13F-final, so they're fetched once.
    private const int BackfillQuarters = 20;

    // 13F data changes quarterly, so a slow refresh is fine — the backfill re-runs at most once
    // per day per stock, picking up new-season data + late-filer updates to recent quarters.
    private static readonly TimeSpan StalenessWindow = TimeSpan.FromDays(1);

    // Recent quarters can still change as late 13Fs land, so refresh them even when cached.
    private const int AlwaysRefreshRecentQuarters = 2;

    public async Task<StockInvestorsHistoryDto?> Handle(GetStockAllInstitutionsHistoryQuery request, CancellationToken ct)
    {
        var ticker = request.Ticker.Trim().ToUpperInvariant();
        if (ticker.Length == 0) return null;

        var map = await stockRepo.GetTickerIdMapAsync([ticker], ct);
        if (!map.TryGetValue(ticker, out var stockId)) return null; // unknown ticker

        await BackfillIfStaleAsync(ticker, stockId, ct);

        // Skip the all-null "checked, no data" marker rows — the trend only shows real quarters.
        var summaries = await summaryRepo.GetAllForSymbolAsync(ticker, ct);
        var points = summaries
            .Where(s => s.InvestorsHolding != null)
            .Select(s => new StockInvestorsHistoryPointDto(
                Year: s.Year,
                Quarter: s.Quarter,
                Label: InvestorsMapper.FormatQuarterLabel(s.Year, s.Quarter),
                HoldersCount: s.InvestorsHolding ?? 0,
                TotalShares: s.NumberOf13FShares ?? 0,
                TotalValueUsd: s.TotalInvested ?? 0,
                // FMP's true all-institutions figure — no shares-outstanding approximation needed.
                PctHeldByInstitutions: s.OwnershipPercent))
            .ToList();

        return new StockInvestorsHistoryDto(ticker, points);
    }

    private async Task BackfillIfStaleAsync(string ticker, Guid stockId, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var lastImportedAt = await importStateRepo.GetLastImportedAtAsync(
            stockId, ImportDataTypes.StockPositionsHistory, ct);
        if (lastImportedAt is not null && lastImportedAt >= now - StalenessWindow)
            return; // fresh enough — serve cache

        var latest = await holdingRepo.GetGloballyLatestQuarterAsync(ct);
        if (latest is null) return; // no 13F anchor yet — nothing to fetch

        var existing = (await summaryRepo.GetAllForSymbolAsync(ticker, ct))
            .Select(s => (s.Year, s.Quarter))
            .ToHashSet();

        var window = QuartersBack(latest.Value.Year, latest.Value.Quarter, BackfillQuarters);
        for (var i = 0; i < window.Count; i++)
        {
            var (year, quarter) = window[i];
            // Fetch missing quarters once; always refresh the most-recent few (they still change).
            if (existing.Contains((year, quarter)) && i >= AlwaysRefreshRecentQuarters)
                continue;

            // SummaryOnly = the 1-call symbol-positions-summary fetch + upsert (reuses the lazy path;
            // leaves the paged stock_holders cache alone). Empty quarters get a null-metric marker.
            await sender.Send(new ImportStockHoldersCommand(ticker, year, quarter, SummaryOnly: true), ct);
        }

        await importStateRepo.MarkImportedAsync(stockId, ImportDataTypes.StockPositionsHistory, now, ct);
    }

    // The last `count` calendar quarters ending at (year, quarter), newest first.
    private static List<(int Year, int Quarter)> QuartersBack(int year, int quarter, int count)
    {
        var result = new List<(int, int)>(count);
        for (var i = 0; i < count; i++)
        {
            result.Add((year, quarter));
            quarter--;
            if (quarter < 1) { quarter = 4; year--; }
        }
        return result;
    }
}
