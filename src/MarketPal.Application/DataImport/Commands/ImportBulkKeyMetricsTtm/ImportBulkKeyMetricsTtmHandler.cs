using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Common.Models;
using MarketPal.Domain.Financials;
using MediatR;

namespace MarketPal.Application.DataImport.Commands.ImportBulkKeyMetricsTtm;

public class ImportBulkKeyMetricsTtmHandler(
    IFmpClient fmpClient,
    IStockRepository stockRepository,
    IKeyMetricsTtmRepository keyMetricsTtmRepository)
    : IRequestHandler<ImportBulkKeyMetricsTtmCommand>
{
    public async Task Handle(ImportBulkKeyMetricsTtmCommand request, CancellationToken ct)
    {
        // Fetch data from FMP
        var metricsData = await fmpClient.GetBulkKeyMetricsTtmAsync(ct);

        if (metricsData.Count == 0)
            return;

        // Resolve symbols → Stocks
        var tickers = metricsData.Select(m => m.Symbol.ToUpper()).Distinct().ToList();
        var stocks = await stockRepository.GetByTickersAsync(tickers, ct);
        var stockByTicker = stocks.ToDictionary(s => s.Ticker.ToUpper());

        // Filter to only metrics whose stock exists in our DB
        var matched = metricsData
            .Where(m => stockByTicker.ContainsKey(m.Symbol.ToUpper()))
            .ToList();

        if (matched.Count == 0)
            return;
        
        var stockIds = matched
            .Select(m => stockByTicker[m.Symbol.ToUpper()].Id)
            .Distinct()
            .ToList();
        var existing = await keyMetricsTtmRepository.GetByStockIdsAsync(stockIds, ct);
        var existingByStockId = existing.ToDictionary(e => e.StockId);
        
        var toInsert = new List<KeyMetricsTtm>();
        var now = DateTime.UtcNow;

        foreach (var data in matched)
        {
            var stock = stockByTicker[data.Symbol.ToUpper()];

            if (existingByStockId.TryGetValue(stock.Id, out var entity))
            {
                UpdateEntity(entity, data, now);
            }
            else
            {
                toInsert.Add(CreateEntity(data, stock.Id, now));
            }
        }

        if (toInsert.Count > 0)
            keyMetricsTtmRepository.AddRange(toInsert);

        await keyMetricsTtmRepository.SaveChangesAsync(ct);
    }

    private static void UpdateEntity(KeyMetricsTtm entity, FmpKeyMetricsTtmData data, DateTime now)
    {
        entity.LastImportedAt = now;
        entity.UpdatedAt = now;

        // Per-share metrics
        entity.RevenuePerShare = data.RevenuePerShare;
        entity.NetIncomePerShare = data.NetIncomePerShare;
        entity.OperatingCashFlowPerShare = data.OperatingCashFlowPerShare;
        entity.FreeCashFlowPerShare = data.FreeCashFlowPerShare;
        entity.CashPerShare = data.CashPerShare;
        entity.BookValuePerShare = data.BookValuePerShare;
        entity.TangibleBookValuePerShare = data.TangibleBookValuePerShare;
        entity.ShareholdersEquityPerShare = data.ShareholdersEquityPerShare;
        entity.InterestDebtPerShare = data.InterestDebtPerShare;
        entity.CapexPerShare = data.CapexPerShare;

        // Valuation ratios
        entity.PeRatio = data.PeRatio;
        entity.PriceToSalesRatio = data.PriceToSalesRatio;
        entity.PbRatio = data.PbRatio;
        entity.PtbRatio = data.PtbRatio;
        entity.EvToSales = data.EvToSales;
        entity.EnterpriseValueOverEbitda = data.EnterpriseValueOverEbitda;
        entity.EvToOperatingCashFlow = data.EvToOperatingCashFlow;
        entity.EvToFreeCashFlow = data.EvToFreeCashFlow;
        entity.PocfRatio = data.PocfRatio;
        entity.PfcfRatio = data.PfcfRatio;

        // Yield & payout
        entity.EarningsYield = data.EarningsYield;
        entity.FreeCashFlowYield = data.FreeCashFlowYield;
        entity.DividendYield = data.DividendYield;
        entity.PayoutRatio = data.PayoutRatio;

        // Profitability & quality
        entity.Roic = data.Roic;
        entity.ReturnOnTangibleAssets = data.ReturnOnTangibleAssets;
        entity.Roe = data.Roe;
        entity.IncomeQuality = data.IncomeQuality;

        // Leverage & liquidity
        entity.DebtToEquity = data.DebtToEquity;
        entity.DebtToAssets = data.DebtToAssets;
        entity.NetDebtToEbitda = data.NetDebtToEbitda;
        entity.CurrentRatio = data.CurrentRatio;
        entity.InterestCoverage = data.InterestCoverage;

        // Efficiency / turnover
        entity.DaysSalesOutstanding = data.DaysSalesOutstanding;
        entity.DaysPayablesOutstanding = data.DaysPayablesOutstanding;
        entity.DaysOfInventoryOnHand = data.DaysOfInventoryOnHand;
        entity.ReceivablesTurnover = data.ReceivablesTurnover;
        entity.PayablesTurnover = data.PayablesTurnover;
        entity.InventoryTurnover = data.InventoryTurnover;

        // Absolute value metrics
        entity.MarketCap = data.MarketCap;
        entity.EnterpriseValue = data.EnterpriseValue;
        entity.WorkingCapital = data.WorkingCapital;
        entity.TangibleAssetValue = data.TangibleAssetValue;
        entity.NetCurrentAssetValue = data.NetCurrentAssetValue;
        entity.GrahamNumber = data.GrahamNumber;
        entity.GrahamNetNet = data.GrahamNetNet;
    }

    private static KeyMetricsTtm CreateEntity(FmpKeyMetricsTtmData data, Guid stockId, DateTime now) => new()
    {
        Id = Guid.NewGuid(),
        StockId = stockId,
        CreatedAt = now,
        UpdatedAt = now,
        LastImportedAt = now,

        // Per-share metrics
        RevenuePerShare = data.RevenuePerShare,
        NetIncomePerShare = data.NetIncomePerShare,
        OperatingCashFlowPerShare = data.OperatingCashFlowPerShare,
        FreeCashFlowPerShare = data.FreeCashFlowPerShare,
        CashPerShare = data.CashPerShare,
        BookValuePerShare = data.BookValuePerShare,
        TangibleBookValuePerShare = data.TangibleBookValuePerShare,
        ShareholdersEquityPerShare = data.ShareholdersEquityPerShare,
        InterestDebtPerShare = data.InterestDebtPerShare,
        CapexPerShare = data.CapexPerShare,

        // Valuation ratios
        PeRatio = data.PeRatio,
        PriceToSalesRatio = data.PriceToSalesRatio,
        PbRatio = data.PbRatio,
        PtbRatio = data.PtbRatio,
        EvToSales = data.EvToSales,
        EnterpriseValueOverEbitda = data.EnterpriseValueOverEbitda,
        EvToOperatingCashFlow = data.EvToOperatingCashFlow,
        EvToFreeCashFlow = data.EvToFreeCashFlow,
        PocfRatio = data.PocfRatio,
        PfcfRatio = data.PfcfRatio,

        // Yield & payout
        EarningsYield = data.EarningsYield,
        FreeCashFlowYield = data.FreeCashFlowYield,
        DividendYield = data.DividendYield,
        PayoutRatio = data.PayoutRatio,

        // Profitability & quality
        Roic = data.Roic,
        ReturnOnTangibleAssets = data.ReturnOnTangibleAssets,
        Roe = data.Roe,
        IncomeQuality = data.IncomeQuality,

        // Leverage & liquidity
        DebtToEquity = data.DebtToEquity,
        DebtToAssets = data.DebtToAssets,
        NetDebtToEbitda = data.NetDebtToEbitda,
        CurrentRatio = data.CurrentRatio,
        InterestCoverage = data.InterestCoverage,

        // Efficiency / turnover
        DaysSalesOutstanding = data.DaysSalesOutstanding,
        DaysPayablesOutstanding = data.DaysPayablesOutstanding,
        DaysOfInventoryOnHand = data.DaysOfInventoryOnHand,
        ReceivablesTurnover = data.ReceivablesTurnover,
        PayablesTurnover = data.PayablesTurnover,
        InventoryTurnover = data.InventoryTurnover,

        // Absolute value metrics
        MarketCap = data.MarketCap,
        EnterpriseValue = data.EnterpriseValue,
        WorkingCapital = data.WorkingCapital,
        TangibleAssetValue = data.TangibleAssetValue,
        NetCurrentAssetValue = data.NetCurrentAssetValue,
        GrahamNumber = data.GrahamNumber,
        GrahamNetNet = data.GrahamNetNet
    };
}
