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
        var stocks = await stockRepository.GetByTickersAsync(tickers, ct);
        var stockByTicker = stocks.ToDictionary(s => s.Ticker.ToUpper());

        var matched = ratiosData
            .Where(r => stockByTicker.ContainsKey(r.Symbol.ToUpper()))
            .ToList();

        if (matched.Count == 0)
        {
            logger.LogWarning("ImportBulkRatiosTtm: no matching stocks found");
            return;
        }

        var stockIds = matched
            .Select(r => stockByTicker[r.Symbol.ToUpper()].Id)
            .Distinct()
            .ToList();
        var existing = await ratiosTtmRepository.GetByStockIdsAsync(stockIds, ct);
        var existingByStockId = existing.ToDictionary(e => e.StockId);

        var toInsert = new List<RatiosTtm>();
        var updated = 0;
        var now = DateTime.UtcNow;

        foreach (var data in matched)
        {
            var stock = stockByTicker[data.Symbol.ToUpper()];

            if (existingByStockId.TryGetValue(stock.Id, out var entity))
            {
                UpdateEntity(entity, data, now);
                updated++;
            }
            else
            {
                toInsert.Add(CreateEntity(data, stock.Id, now));
            }
        }

        if (toInsert.Count > 0)
            ratiosTtmRepository.AddRange(toInsert);

        await ratiosTtmRepository.SaveChangesAsync(ct);

        sw.Stop();
        logger.LogInformation("ImportBulkRatiosTtm: fetched {Fetched}, matched {Matched}, updated {Updated}, inserted {Inserted} — completed in {ElapsedMs}ms",
            ratiosData.Count, matched.Count, updated, toInsert.Count, sw.ElapsedMilliseconds);
    }

    private static void UpdateEntity(RatiosTtm entity, FmpRatiosTtmData data, DateTime now)
    {
        entity.LastImportedAt = now;
        entity.UpdatedAt = now;

        // Profitability margins
        entity.GrossProfitMargin = data.GrossProfitMargin;
        entity.EbitMargin = data.EbitMargin;
        entity.EbitdaMargin = data.EbitdaMargin;
        entity.OperatingProfitMargin = data.OperatingProfitMargin;
        entity.PretaxProfitMargin = data.PretaxProfitMargin;
        entity.ContinuousOperationsProfitMargin = data.ContinuousOperationsProfitMargin;
        entity.NetProfitMargin = data.NetProfitMargin;
        entity.BottomLineProfitMargin = data.BottomLineProfitMargin;

        // Efficiency / turnover
        entity.ReceivablesTurnover = data.ReceivablesTurnover;
        entity.PayablesTurnover = data.PayablesTurnover;
        entity.InventoryTurnover = data.InventoryTurnover;
        entity.FixedAssetTurnover = data.FixedAssetTurnover;
        entity.AssetTurnover = data.AssetTurnover;

        // Liquidity
        entity.CurrentRatio = data.CurrentRatio;
        entity.QuickRatio = data.QuickRatio;
        entity.SolvencyRatio = data.SolvencyRatio;
        entity.CashRatio = data.CashRatio;

        // Valuation
        entity.PriceToEarningsRatio = data.PriceToEarningsRatio;
        entity.PriceToEarningsGrowthRatio = data.PriceToEarningsGrowthRatio;
        entity.ForwardPriceToEarningsGrowthRatio = data.ForwardPriceToEarningsGrowthRatio;
        entity.PriceToBookRatio = data.PriceToBookRatio;
        entity.PriceToSalesRatio = data.PriceToSalesRatio;
        entity.PriceToFreeCashFlowRatio = data.PriceToFreeCashFlowRatio;
        entity.PriceToOperatingCashFlowRatio = data.PriceToOperatingCashFlowRatio;

        // Leverage
        entity.DebtToAssetsRatio = data.DebtToAssetsRatio;
        entity.DebtToEquityRatio = data.DebtToEquityRatio;
        entity.DebtToCapitalRatio = data.DebtToCapitalRatio;
        entity.LongTermDebtToCapitalRatio = data.LongTermDebtToCapitalRatio;
        entity.FinancialLeverageRatio = data.FinancialLeverageRatio;

        // Cash flow
        entity.WorkingCapitalTurnoverRatio = data.WorkingCapitalTurnoverRatio;
        entity.OperatingCashFlowRatio = data.OperatingCashFlowRatio;
        entity.OperatingCashFlowSalesRatio = data.OperatingCashFlowSalesRatio;
        entity.FreeCashFlowOperatingCashFlowRatio = data.FreeCashFlowOperatingCashFlowRatio;
        entity.DebtServiceCoverageRatio = data.DebtServiceCoverageRatio;
        entity.InterestCoverageRatio = data.InterestCoverageRatio;
        entity.ShortTermOperatingCashFlowCoverageRatio = data.ShortTermOperatingCashFlowCoverageRatio;
        entity.OperatingCashFlowCoverageRatio = data.OperatingCashFlowCoverageRatio;
        entity.CapitalExpenditureCoverageRatio = data.CapitalExpenditureCoverageRatio;

        // Dividend
        entity.DividendPaidAndCapexCoverageRatio = data.DividendPaidAndCapexCoverageRatio;
        entity.DividendPayoutRatio = data.DividendPayoutRatio;
        entity.DividendYield = data.DividendYield;
        entity.DividendPerShare = data.DividendPerShare;

        // Per-share metrics
        entity.EnterpriseValue = data.EnterpriseValue;
        entity.RevenuePerShare = data.RevenuePerShare;
        entity.NetIncomePerShare = data.NetIncomePerShare;
        entity.InterestDebtPerShare = data.InterestDebtPerShare;
        entity.CashPerShare = data.CashPerShare;
        entity.BookValuePerShare = data.BookValuePerShare;
        entity.TangibleBookValuePerShare = data.TangibleBookValuePerShare;
        entity.ShareholdersEquityPerShare = data.ShareholdersEquityPerShare;
        entity.OperatingCashFlowPerShare = data.OperatingCashFlowPerShare;
        entity.CapexPerShare = data.CapexPerShare;
        entity.FreeCashFlowPerShare = data.FreeCashFlowPerShare;

        // Other
        entity.NetIncomePerEbt = data.NetIncomePerEbt;
        entity.EbtPerEbit = data.EbtPerEbit;
        entity.PriceToFairValue = data.PriceToFairValue;
        entity.DebtToMarketCap = data.DebtToMarketCap;
        entity.EffectiveTaxRate = data.EffectiveTaxRate;
        entity.EnterpriseValueMultiple = data.EnterpriseValueMultiple;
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
