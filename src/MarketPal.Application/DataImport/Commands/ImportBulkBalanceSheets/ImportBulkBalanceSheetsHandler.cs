using System.Diagnostics;
using MarketPal.Application.Common;
using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Common.Models;
using MarketPal.Application.Common.Models.FmpClient;
using MarketPal.Domain.Financials;
using MediatR;
using Microsoft.Extensions.Logging;

namespace MarketPal.Application.DataImport.Commands.ImportBulkBalanceSheets;

public class ImportBulkBalanceSheetsHandler : IRequestHandler<ImportBulkBalanceSheetsCommand>
{
    private readonly IFmpClient _fmpClient;
    private readonly IStockRepository _stockRepository;
    private readonly IBalanceSheetRepository _balanceSheetRepository;
    private readonly ILogger<ImportBulkBalanceSheetsHandler> _logger;

    public ImportBulkBalanceSheetsHandler(
        IFmpClient fmpClient,
        IStockRepository stockRepository,
        IBalanceSheetRepository balanceSheetRepository,
        ILogger<ImportBulkBalanceSheetsHandler> logger)
    {
        _fmpClient = fmpClient;
        _stockRepository = stockRepository;
        _balanceSheetRepository = balanceSheetRepository;
        _logger = logger;
    }

    public async Task Handle(ImportBulkBalanceSheetsCommand request, CancellationToken ct)
    {
        _logger.LogInformation("ImportBulkBalanceSheets started — year={Year}, period={Period}", request.Year, request.Period);
        var sw = Stopwatch.StartNew();

        var statements = await _fmpClient.GetBulkBalanceSheetsAsync(request.Year, request.Period, ct);

        if (statements.Count == 0)
        {
            _logger.LogWarning("ImportBulkBalanceSheets: no data returned from FMP");
            return;
        }

        var tickers = statements.Select(s => s.Symbol.ToUpper()).Distinct().ToList();
        var tickerIdMap = await _stockRepository.GetTickerIdMapAsync(tickers, ct);

        var matched = statements
            .Where(s => tickerIdMap.ContainsKey(s.Symbol.ToUpper()))
            .ToList();

        if (matched.Count == 0)
        {
            _logger.LogWarning("ImportBulkBalanceSheets: no matching stocks found");
            return;
        }

        var stockIds = matched.Select(s => tickerIdMap[s.Symbol.ToUpper()]).Distinct().ToList();
        var dbPeriods = PeriodMapper.ToDbPeriods(request.Period);
        var existing = await _balanceSheetRepository.GetExistingKeysWithHashAsync(
            stockIds, request.Year, dbPeriods, ct);

        var toInsert = new List<BalanceSheet>();
        var toUpdate = new List<BalanceSheet>();
        var unchanged = 0;

        foreach (var data in matched)
        {
            var stockId = tickerIdMap[data.Symbol.ToUpper()];
            var key = (stockId, data.FiscalYear, data.Period);
            var newHash = FinancialStatementHasher.Compute(data);

            if (existing.TryGetValue(key, out var info))
            {
                if (info.Hash == newHash)
                {
                    unchanged++;
                    continue;
                }

                // Hash mismatch (or missing hash on a pre-backfill row) → restate the row in place.
                // Carry over Id and CreatedAt from the existing record so EF's full-row UPDATE preserves them.
                var entity = CreateEntity(data, stockId);
                entity.Id = info.Id;
                entity.CreatedAt = info.CreatedAt;
                entity.UpdatedAt = DateTime.UtcNow;
                entity.Hash = newHash;
                toUpdate.Add(entity);
            }
            else
            {
                var entity = CreateEntity(data, stockId);
                entity.Hash = newHash;
                toInsert.Add(entity);
            }
        }

        if (toInsert.Count == 0 && toUpdate.Count == 0)
        {
            sw.Stop();
            _logger.LogInformation(
                "ImportBulkBalanceSheets: all {Matched} matched records unchanged — completed in {ElapsedMs}ms",
                matched.Count, sw.ElapsedMilliseconds);
            return;
        }

        const int batchSize = 2000;
        await SaveInBatchesAsync(toInsert, batchSize, isUpdate: false, ct);
        await SaveInBatchesAsync(toUpdate, batchSize, isUpdate: true, ct);

        sw.Stop();
        _logger.LogInformation(
            "ImportBulkBalanceSheets: fetched {Fetched}, matched {Matched}, inserted {Inserted}, updated {Updated}, unchanged {Unchanged} — completed in {ElapsedMs}ms",
            statements.Count, matched.Count, toInsert.Count, toUpdate.Count, unchanged, sw.ElapsedMilliseconds);
    }

    private async Task SaveInBatchesAsync(List<BalanceSheet> entities, int batchSize, bool isUpdate, CancellationToken ct)
    {
        if (entities.Count == 0) return;

        var totalBatches = (entities.Count + batchSize - 1) / batchSize;
        var verb = isUpdate ? "updated" : "inserted";

        for (var i = 0; i < entities.Count; i += batchSize)
        {
            var batch = entities.Skip(i).Take(batchSize).ToList();
            if (isUpdate)
                _balanceSheetRepository.UpdateRange(batch);
            else
                _balanceSheetRepository.AddRange(batch);

            await _balanceSheetRepository.SaveChangesAsync(ct);
            _balanceSheetRepository.ClearChangeTracker();

            _logger.LogInformation("ImportBulkBalanceSheets: {Verb} batch {BatchNum}/{TotalBatches} ({BatchCount} records)",
                verb, i / batchSize + 1, totalBatches, batch.Count);
        }
    }

    private static BalanceSheet CreateEntity(FmpBalanceSheetData data, Guid stockId) => new()
    {
        Id = Guid.NewGuid(),
        StockId = stockId,
        Date = data.Date,
        Period = data.Period,
        FiscalYear = data.FiscalYear,
        ReportedCurrency = data.ReportedCurrency,
        FilingDate = data.FilingDate,
        AcceptedDate = DateTime.SpecifyKind(data.AcceptedDate, DateTimeKind.Utc),
        Cik = data.Cik,
        CashAndCashEquivalents = data.CashAndCashEquivalents,
        ShortTermInvestments = data.ShortTermInvestments,
        CashAndShortTermInvestments = data.CashAndShortTermInvestments,
        NetReceivables = data.NetReceivables,
        AccountsReceivables = data.AccountsReceivables,
        OtherReceivables = data.OtherReceivables,
        Inventory = data.Inventory,
        Prepaids = data.Prepaids,
        OtherCurrentAssets = data.OtherCurrentAssets,
        TotalCurrentAssets = data.TotalCurrentAssets,
        PropertyPlantEquipmentNet = data.PropertyPlantEquipmentNet,
        Goodwill = data.Goodwill,
        IntangibleAssets = data.IntangibleAssets,
        GoodwillAndIntangibleAssets = data.GoodwillAndIntangibleAssets,
        LongTermInvestments = data.LongTermInvestments,
        TaxAssets = data.TaxAssets,
        OtherNonCurrentAssets = data.OtherNonCurrentAssets,
        TotalNonCurrentAssets = data.TotalNonCurrentAssets,
        OtherAssets = data.OtherAssets,
        TotalAssets = data.TotalAssets,
        TotalPayables = data.TotalPayables,
        AccountPayables = data.AccountPayables,
        OtherPayables = data.OtherPayables,
        AccruedExpenses = data.AccruedExpenses,
        ShortTermDebt = data.ShortTermDebt,
        CapitalLeaseObligationsCurrent = data.CapitalLeaseObligationsCurrent,
        TaxPayables = data.TaxPayables,
        DeferredRevenue = data.DeferredRevenue,
        OtherCurrentLiabilities = data.OtherCurrentLiabilities,
        TotalCurrentLiabilities = data.TotalCurrentLiabilities,
        LongTermDebt = data.LongTermDebt,
        CapitalLeaseObligationsNonCurrent = data.CapitalLeaseObligationsNonCurrent,
        DeferredRevenueNonCurrent = data.DeferredRevenueNonCurrent,
        DeferredTaxLiabilitiesNonCurrent = data.DeferredTaxLiabilitiesNonCurrent,
        OtherNonCurrentLiabilities = data.OtherNonCurrentLiabilities,
        TotalNonCurrentLiabilities = data.TotalNonCurrentLiabilities,
        OtherLiabilities = data.OtherLiabilities,
        CapitalLeaseObligations = data.CapitalLeaseObligations,
        TotalLiabilities = data.TotalLiabilities,
        TreasuryStock = data.TreasuryStock,
        PreferredStock = data.PreferredStock,
        CommonStock = data.CommonStock,
        RetainedEarnings = data.RetainedEarnings,
        AdditionalPaidInCapital = data.AdditionalPaidInCapital,
        AccumulatedOtherComprehensiveIncomeLoss = data.AccumulatedOtherComprehensiveIncomeLoss,
        OtherTotalStockholdersEquity = data.OtherTotalStockholdersEquity,
        TotalStockholdersEquity = data.TotalStockholdersEquity,
        TotalEquity = data.TotalEquity,
        MinorityInterest = data.MinorityInterest,
        TotalLiabilitiesAndTotalEquity = data.TotalLiabilitiesAndTotalEquity,
        TotalInvestments = data.TotalInvestments,
        TotalDebt = data.TotalDebt,
        NetDebt = data.NetDebt,
        CreatedAt = DateTime.UtcNow,
        UpdatedAt = DateTime.UtcNow
    };
}
