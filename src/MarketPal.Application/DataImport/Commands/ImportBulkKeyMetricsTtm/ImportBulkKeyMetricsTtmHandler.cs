using System.Diagnostics;
using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Common.Models;
using MarketPal.Domain.Financials;
using MediatR;
using Microsoft.Extensions.Logging;

namespace MarketPal.Application.DataImport.Commands.ImportBulkKeyMetricsTtm;

public class ImportBulkKeyMetricsTtmHandler(
    IFmpClient fmpClient,
    IStockRepository stockRepository,
    IKeyMetricsTtmRepository keyMetricsTtmRepository,
    ILogger<ImportBulkKeyMetricsTtmHandler> logger)
    : IRequestHandler<ImportBulkKeyMetricsTtmCommand>
{
    public async Task Handle(ImportBulkKeyMetricsTtmCommand request, CancellationToken ct)
    {
        logger.LogInformation("ImportBulkKeyMetricsTtm started");
        var sw = Stopwatch.StartNew();

        var metricsData = await fmpClient.GetBulkKeyMetricsTtmAsync(ct);

        if (metricsData.Count == 0)
        {
            logger.LogWarning("ImportBulkKeyMetricsTtm: no data returned from FMP");
            return;
        }

        var tickers = metricsData.Select(m => m.Symbol.ToUpper()).Distinct().ToList();
        var stocks = await stockRepository.GetByTickersAsync(tickers, ct);
        var stockByTicker = stocks.ToDictionary(s => s.Ticker.ToUpper());

        var matched = metricsData
            .Where(m => stockByTicker.ContainsKey(m.Symbol.ToUpper()))
            .ToList();

        if (matched.Count == 0)
        {
            logger.LogWarning("ImportBulkKeyMetricsTtm: no matching stocks found");
            return;
        }

        var stockIds = matched
            .Select(m => stockByTicker[m.Symbol.ToUpper()].Id)
            .Distinct()
            .ToList();
        var existing = await keyMetricsTtmRepository.GetByStockIdsAsync(stockIds, ct);
        var existingByStockId = existing.ToDictionary(e => e.StockId);

        var toInsert = new List<KeyMetricsTtm>();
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
            keyMetricsTtmRepository.AddRange(toInsert);

        await keyMetricsTtmRepository.SaveChangesAsync(ct);

        sw.Stop();
        logger.LogInformation("ImportBulkKeyMetricsTtm: fetched {Fetched}, matched {Matched}, updated {Updated}, inserted {Inserted} — completed in {ElapsedMs}ms",
            metricsData.Count, matched.Count, updated, toInsert.Count, sw.ElapsedMilliseconds);
    }

    private static void UpdateEntity(KeyMetricsTtm entity, FmpKeyMetricsTtmData data, DateTime now)
    {
        entity.LastImportedAt = now;
        entity.UpdatedAt = now;

        entity.MarketCap = data.MarketCap;
        entity.EnterpriseValue = data.EnterpriseValue;
        entity.EvToSales = data.EvToSales;
        entity.EvToOperatingCashFlow = data.EvToOperatingCashFlow;
        entity.EvToFreeCashFlow = data.EvToFreeCashFlow;
        entity.EvToEbitda = data.EvToEbitda;
        entity.NetDebtToEbitda = data.NetDebtToEbitda;

        entity.CurrentRatio = data.CurrentRatio;
        entity.IncomeQuality = data.IncomeQuality;

        entity.GrahamNumber = data.GrahamNumber;
        entity.GrahamNetNet = data.GrahamNetNet;

        entity.TaxBurden = data.TaxBurden;
        entity.InterestBurden = data.InterestBurden;

        entity.WorkingCapital = data.WorkingCapital;
        entity.InvestedCapital = data.InvestedCapital;

        entity.ReturnOnAssets = data.ReturnOnAssets;
        entity.OperatingReturnOnAssets = data.OperatingReturnOnAssets;
        entity.ReturnOnTangibleAssets = data.ReturnOnTangibleAssets;
        entity.ReturnOnEquity = data.ReturnOnEquity;
        entity.ReturnOnInvestedCapital = data.ReturnOnInvestedCapital;
        entity.ReturnOnCapitalEmployed = data.ReturnOnCapitalEmployed;

        entity.EarningsYield = data.EarningsYield;
        entity.FreeCashFlowYield = data.FreeCashFlowYield;

        entity.CapexToOperatingCashFlow = data.CapexToOperatingCashFlow;
        entity.CapexToDepreciation = data.CapexToDepreciation;
        entity.CapexToRevenue = data.CapexToRevenue;

        entity.SgaToRevenue = data.SgaToRevenue;
        entity.RndToRevenue = data.RndToRevenue;
        entity.StockBasedCompensationToRevenue = data.StockBasedCompensationToRevenue;
        entity.IntangiblesToTotalAssets = data.IntangiblesToTotalAssets;

        entity.AverageReceivables = data.AverageReceivables;
        entity.AveragePayables = data.AveragePayables;
        entity.AverageInventory = data.AverageInventory;

        entity.DaysOfSalesOutstanding = data.DaysOfSalesOutstanding;
        entity.DaysOfPayablesOutstanding = data.DaysOfPayablesOutstanding;
        entity.DaysOfInventoryOutstanding = data.DaysOfInventoryOutstanding;
        entity.OperatingCycle = data.OperatingCycle;
        entity.CashConversionCycle = data.CashConversionCycle;

        entity.FreeCashFlowToEquity = data.FreeCashFlowToEquity;
        entity.FreeCashFlowToFirm = data.FreeCashFlowToFirm;

        entity.TangibleAssetValue = data.TangibleAssetValue;
        entity.NetCurrentAssetValue = data.NetCurrentAssetValue;
    }

    private static KeyMetricsTtm CreateEntity(FmpKeyMetricsTtmData data, Guid stockId, DateTime now) => new()
    {
        Id = Guid.NewGuid(),
        StockId = stockId,
        CreatedAt = now,
        UpdatedAt = now,
        LastImportedAt = now,

        MarketCap = data.MarketCap,
        EnterpriseValue = data.EnterpriseValue,
        EvToSales = data.EvToSales,
        EvToOperatingCashFlow = data.EvToOperatingCashFlow,
        EvToFreeCashFlow = data.EvToFreeCashFlow,
        EvToEbitda = data.EvToEbitda,
        NetDebtToEbitda = data.NetDebtToEbitda,

        CurrentRatio = data.CurrentRatio,
        IncomeQuality = data.IncomeQuality,

        GrahamNumber = data.GrahamNumber,
        GrahamNetNet = data.GrahamNetNet,

        TaxBurden = data.TaxBurden,
        InterestBurden = data.InterestBurden,

        WorkingCapital = data.WorkingCapital,
        InvestedCapital = data.InvestedCapital,

        ReturnOnAssets = data.ReturnOnAssets,
        OperatingReturnOnAssets = data.OperatingReturnOnAssets,
        ReturnOnTangibleAssets = data.ReturnOnTangibleAssets,
        ReturnOnEquity = data.ReturnOnEquity,
        ReturnOnInvestedCapital = data.ReturnOnInvestedCapital,
        ReturnOnCapitalEmployed = data.ReturnOnCapitalEmployed,

        EarningsYield = data.EarningsYield,
        FreeCashFlowYield = data.FreeCashFlowYield,

        CapexToOperatingCashFlow = data.CapexToOperatingCashFlow,
        CapexToDepreciation = data.CapexToDepreciation,
        CapexToRevenue = data.CapexToRevenue,

        SgaToRevenue = data.SgaToRevenue,
        RndToRevenue = data.RndToRevenue,
        StockBasedCompensationToRevenue = data.StockBasedCompensationToRevenue,
        IntangiblesToTotalAssets = data.IntangiblesToTotalAssets,

        AverageReceivables = data.AverageReceivables,
        AveragePayables = data.AveragePayables,
        AverageInventory = data.AverageInventory,

        DaysOfSalesOutstanding = data.DaysOfSalesOutstanding,
        DaysOfPayablesOutstanding = data.DaysOfPayablesOutstanding,
        DaysOfInventoryOutstanding = data.DaysOfInventoryOutstanding,
        OperatingCycle = data.OperatingCycle,
        CashConversionCycle = data.CashConversionCycle,

        FreeCashFlowToEquity = data.FreeCashFlowToEquity,
        FreeCashFlowToFirm = data.FreeCashFlowToFirm,

        TangibleAssetValue = data.TangibleAssetValue,
        NetCurrentAssetValue = data.NetCurrentAssetValue
    };
}
