using System.Diagnostics;
using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Common.Models;
using MarketPal.Domain.Financials;
using MediatR;
using Microsoft.Extensions.Logging;

namespace MarketPal.Application.DataImport.Commands.ImportBulkRatiosTtm;

public class ImportBulkRatiosTtmHandler(
    IFmpClient fmpClient,
    IStockRepository stockRepository,
    IRatiosTtmRepository ratiosTtmRepository,
    ILogger<ImportBulkRatiosTtmHandler> logger)
    : IRequestHandler<ImportBulkRatiosTtmCommand>
{
    public async Task Handle(ImportBulkRatiosTtmCommand request, CancellationToken ct)
    {
        logger.LogInformation("ImportBulkRatiosTtm started");
        var sw = Stopwatch.StartNew();

        var ratiosData = await fmpClient.GetBulkRatiosTtmAsync(ct);

        if (ratiosData.Count == 0)
        {
            logger.LogWarning("ImportBulkRatiosTtm: no data returned from FMP");
            return;
        }

        var tickers = ratiosData.Select(r => r.Symbol.ToUpper()).Distinct().ToList();
        var tickerIdMap = await stockRepository.GetTickerIdMapAsync(tickers, ct);

        var matched = ratiosData
            .Where(r => tickerIdMap.ContainsKey(r.Symbol.ToUpper()))
            .ToList();

        if (matched.Count == 0)
        {
            logger.LogWarning("ImportBulkRatiosTtm: no matching stocks found");
            return;
        }

        var stockIds = matched
            .Select(r => tickerIdMap[r.Symbol.ToUpper()])
            .Distinct()
            .ToList();
        var existing = await ratiosTtmRepository.GetByStockIdsAsync(stockIds, ct);
        var existingByStockId = existing.ToDictionary(e => e.StockId);

        var toInsert = new List<RatiosTtm>();
        var toUpdate = new List<RatiosTtm>();
        var now = DateTime.UtcNow;

        foreach (var data in matched)
        {
            var stockId = tickerIdMap[data.Symbol.ToUpper()];
            var entity = CreateEntity(data, stockId, now);

            if (existingByStockId.TryGetValue(stockId, out var current))
            {
                // Rebuild the row and carry the original Id + CreatedAt so EF issues a full-row UPDATE.
                // (Existing rows are read AsNoTracking, so mutating them in place would never persist.)
                entity.Id = current.Id;
                entity.CreatedAt = current.CreatedAt;
                toUpdate.Add(entity);
            }
            else
            {
                toInsert.Add(entity);
            }
        }

        const int batchSize = 2000;
        await SaveInBatchesAsync(toInsert, batchSize, isUpdate: false, ct);
        await SaveInBatchesAsync(toUpdate, batchSize, isUpdate: true, ct);

        sw.Stop();
        logger.LogInformation("ImportBulkRatiosTtm: fetched {Fetched}, matched {Matched}, updated {Updated}, inserted {Inserted} — completed in {ElapsedMs}ms",
            ratiosData.Count, matched.Count, toUpdate.Count, toInsert.Count, sw.ElapsedMilliseconds);
    }

    private async Task SaveInBatchesAsync(List<RatiosTtm> entities, int batchSize, bool isUpdate, CancellationToken ct)
    {
        if (entities.Count == 0) return;

        for (var i = 0; i < entities.Count; i += batchSize)
        {
            var batch = entities.Skip(i).Take(batchSize).ToList();
            if (isUpdate)
                ratiosTtmRepository.UpdateRange(batch);
            else
                ratiosTtmRepository.AddRange(batch);

            await ratiosTtmRepository.SaveChangesAsync(ct);
            ratiosTtmRepository.ClearChangeTracker();
        }
    }

    private static RatiosTtm CreateEntity(FmpRatiosTtmData data, Guid stockId, DateTime now) => new()
    {
        Id = Guid.NewGuid(),
        StockId = stockId,
        CreatedAt = now,
        UpdatedAt = now,
        LastImportedAt = now,

        // Profitability margins
        GrossProfitMargin = data.GrossProfitMargin,
        EbitMargin = data.EbitMargin,
        EbitdaMargin = data.EbitdaMargin,
        OperatingProfitMargin = data.OperatingProfitMargin,
        PretaxProfitMargin = data.PretaxProfitMargin,
        ContinuousOperationsProfitMargin = data.ContinuousOperationsProfitMargin,
        NetProfitMargin = data.NetProfitMargin,
        BottomLineProfitMargin = data.BottomLineProfitMargin,

        // Efficiency / turnover
        ReceivablesTurnover = data.ReceivablesTurnover,
        PayablesTurnover = data.PayablesTurnover,
        InventoryTurnover = data.InventoryTurnover,
        FixedAssetTurnover = data.FixedAssetTurnover,
        AssetTurnover = data.AssetTurnover,

        // Liquidity
        CurrentRatio = data.CurrentRatio,
        QuickRatio = data.QuickRatio,
        SolvencyRatio = data.SolvencyRatio,
        CashRatio = data.CashRatio,

        // Valuation
        PriceToEarningsRatio = data.PriceToEarningsRatio,
        PriceToEarningsGrowthRatio = data.PriceToEarningsGrowthRatio,
        ForwardPriceToEarningsGrowthRatio = data.ForwardPriceToEarningsGrowthRatio,
        PriceToBookRatio = data.PriceToBookRatio,
        PriceToSalesRatio = data.PriceToSalesRatio,
        PriceToFreeCashFlowRatio = data.PriceToFreeCashFlowRatio,
        PriceToOperatingCashFlowRatio = data.PriceToOperatingCashFlowRatio,

        // Leverage
        DebtToAssetsRatio = data.DebtToAssetsRatio,
        DebtToEquityRatio = data.DebtToEquityRatio,
        DebtToCapitalRatio = data.DebtToCapitalRatio,
        LongTermDebtToCapitalRatio = data.LongTermDebtToCapitalRatio,
        FinancialLeverageRatio = data.FinancialLeverageRatio,

        // Cash flow
        WorkingCapitalTurnoverRatio = data.WorkingCapitalTurnoverRatio,
        OperatingCashFlowRatio = data.OperatingCashFlowRatio,
        OperatingCashFlowSalesRatio = data.OperatingCashFlowSalesRatio,
        FreeCashFlowOperatingCashFlowRatio = data.FreeCashFlowOperatingCashFlowRatio,
        DebtServiceCoverageRatio = data.DebtServiceCoverageRatio,
        InterestCoverageRatio = data.InterestCoverageRatio,
        ShortTermOperatingCashFlowCoverageRatio = data.ShortTermOperatingCashFlowCoverageRatio,
        OperatingCashFlowCoverageRatio = data.OperatingCashFlowCoverageRatio,
        CapitalExpenditureCoverageRatio = data.CapitalExpenditureCoverageRatio,

        // Dividend
        DividendPaidAndCapexCoverageRatio = data.DividendPaidAndCapexCoverageRatio,
        DividendPayoutRatio = data.DividendPayoutRatio,
        DividendYield = data.DividendYield,
        DividendPerShare = data.DividendPerShare,

        // Per-share metrics
        EnterpriseValue = data.EnterpriseValue,
        RevenuePerShare = data.RevenuePerShare,
        NetIncomePerShare = data.NetIncomePerShare,
        InterestDebtPerShare = data.InterestDebtPerShare,
        CashPerShare = data.CashPerShare,
        BookValuePerShare = data.BookValuePerShare,
        TangibleBookValuePerShare = data.TangibleBookValuePerShare,
        ShareholdersEquityPerShare = data.ShareholdersEquityPerShare,
        OperatingCashFlowPerShare = data.OperatingCashFlowPerShare,
        CapexPerShare = data.CapexPerShare,
        FreeCashFlowPerShare = data.FreeCashFlowPerShare,

        // Other
        NetIncomePerEbt = data.NetIncomePerEbt,
        EbtPerEbit = data.EbtPerEbit,
        PriceToFairValue = data.PriceToFairValue,
        DebtToMarketCap = data.DebtToMarketCap,
        EffectiveTaxRate = data.EffectiveTaxRate,
        EnterpriseValueMultiple = data.EnterpriseValueMultiple
    };
}
