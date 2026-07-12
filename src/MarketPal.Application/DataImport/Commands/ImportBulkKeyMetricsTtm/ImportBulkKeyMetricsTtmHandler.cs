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
        var tickerIdMap = await stockRepository.GetTickerIdMapAsync(tickers, ct);

        var matched = metricsData
            .Where(m => tickerIdMap.ContainsKey(m.Symbol.ToUpper()))
            .ToList();

        if (matched.Count == 0)
        {
            logger.LogWarning("ImportBulkKeyMetricsTtm: no matching stocks found");
            return;
        }

        var stockIds = matched
            .Select(m => tickerIdMap[m.Symbol.ToUpper()])
            .Distinct()
            .ToList();
        var existing = await keyMetricsTtmRepository.GetByStockIdsAsync(stockIds, ct);
        var existingByStockId = existing.ToDictionary(e => e.StockId);

        var toInsert = new List<KeyMetricsTtm>();
        var toUpdate = new List<KeyMetricsTtm>();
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
        logger.LogInformation("ImportBulkKeyMetricsTtm: fetched {Fetched}, matched {Matched}, updated {Updated}, inserted {Inserted} — completed in {ElapsedMs}ms",
            metricsData.Count, matched.Count, toUpdate.Count, toInsert.Count, sw.ElapsedMilliseconds);
    }

    private async Task SaveInBatchesAsync(List<KeyMetricsTtm> entities, int batchSize, bool isUpdate, CancellationToken ct)
    {
        if (entities.Count == 0) return;

        for (var i = 0; i < entities.Count; i += batchSize)
        {
            var batch = entities.Skip(i).Take(batchSize).ToList();
            if (isUpdate)
                keyMetricsTtmRepository.UpdateRange(batch);
            else
                keyMetricsTtmRepository.AddRange(batch);

            await keyMetricsTtmRepository.SaveChangesAsync(ct);
            keyMetricsTtmRepository.ClearChangeTracker();
        }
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
