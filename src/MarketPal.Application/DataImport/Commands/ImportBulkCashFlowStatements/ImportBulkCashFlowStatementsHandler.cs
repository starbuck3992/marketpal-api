using System.Diagnostics;
using MarketPal.Application.Common;
using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Common.Models;
using MarketPal.Application.Common.Models.FmpClient;
using MarketPal.Domain.Financials;
using MediatR;
using Microsoft.Extensions.Logging;

namespace MarketPal.Application.DataImport.Commands.ImportBulkCashFlowStatements;

public class ImportBulkCashFlowStatementsHandler : IRequestHandler<ImportBulkCashFlowStatementsCommand>
{
    private readonly IFmpClient _fmpClient;
    private readonly IStockRepository _stockRepository;
    private readonly ICashFlowStatementRepository _cashFlowStatementRepository;
    private readonly ILogger<ImportBulkCashFlowStatementsHandler> _logger;

    public ImportBulkCashFlowStatementsHandler(
        IFmpClient fmpClient,
        IStockRepository stockRepository,
        ICashFlowStatementRepository cashFlowStatementRepository,
        ILogger<ImportBulkCashFlowStatementsHandler> logger)
    {
        _fmpClient = fmpClient;
        _stockRepository = stockRepository;
        _cashFlowStatementRepository = cashFlowStatementRepository;
        _logger = logger;
    }

    public async Task Handle(ImportBulkCashFlowStatementsCommand request, CancellationToken ct)
    {
        _logger.LogInformation("ImportBulkCashFlowStatements started — year={Year}, period={Period}", request.Year, request.Period);
        var sw = Stopwatch.StartNew();

        var statements = await _fmpClient.GetBulkCashFlowStatementsAsync(request.Year, request.Period, ct);

        if (statements.Count == 0)
        {
            _logger.LogWarning("ImportBulkCashFlowStatements: no data returned from FMP");
            return;
        }

        var tickers = statements.Select(s => s.Symbol.ToUpper()).Distinct().ToList();
        var tickerIdMap = await _stockRepository.GetTickerIdMapAsync(tickers, ct);

        var matched = statements
            .Where(s => tickerIdMap.ContainsKey(s.Symbol.ToUpper()))
            .ToList();

        if (matched.Count == 0)
        {
            _logger.LogWarning("ImportBulkCashFlowStatements: no matching stocks found");
            return;
        }

        var stockIds = matched.Select(s => tickerIdMap[s.Symbol.ToUpper()]).Distinct().ToList();
        var dbPeriods = PeriodMapper.ToDbPeriods(request.Period);
        var existing = await _cashFlowStatementRepository.GetExistingKeysWithHashAsync(
            stockIds, request.Year, dbPeriods, ct);

        var toInsert = new List<CashFlowStatement>();
        var toUpdate = new List<CashFlowStatement>();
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
                "ImportBulkCashFlowStatements: all {Matched} matched records unchanged — completed in {ElapsedMs}ms",
                matched.Count, sw.ElapsedMilliseconds);
            return;
        }

        const int batchSize = 2000;
        await SaveInBatchesAsync(toInsert, batchSize, isUpdate: false, ct);
        await SaveInBatchesAsync(toUpdate, batchSize, isUpdate: true, ct);

        sw.Stop();
        _logger.LogInformation(
            "ImportBulkCashFlowStatements: fetched {Fetched}, matched {Matched}, inserted {Inserted}, updated {Updated}, unchanged {Unchanged} — completed in {ElapsedMs}ms",
            statements.Count, matched.Count, toInsert.Count, toUpdate.Count, unchanged, sw.ElapsedMilliseconds);
    }

    private async Task SaveInBatchesAsync(List<CashFlowStatement> entities, int batchSize, bool isUpdate, CancellationToken ct)
    {
        if (entities.Count == 0) return;

        var totalBatches = (entities.Count + batchSize - 1) / batchSize;
        var verb = isUpdate ? "updated" : "inserted";

        for (var i = 0; i < entities.Count; i += batchSize)
        {
            var batch = entities.Skip(i).Take(batchSize).ToList();
            if (isUpdate)
                _cashFlowStatementRepository.UpdateRange(batch);
            else
                _cashFlowStatementRepository.AddRange(batch);

            await _cashFlowStatementRepository.SaveChangesAsync(ct);
            _cashFlowStatementRepository.ClearChangeTracker();

            _logger.LogInformation("ImportBulkCashFlowStatements: {Verb} batch {BatchNum}/{TotalBatches} ({BatchCount} records)",
                verb, i / batchSize + 1, totalBatches, batch.Count);
        }
    }

    private static CashFlowStatement CreateEntity(FmpCashFlowStatementData data, Guid stockId) => new()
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
        NetIncome = data.NetIncome,
        DepreciationAndAmortization = data.DepreciationAndAmortization,
        DeferredIncomeTax = data.DeferredIncomeTax,
        StockBasedCompensation = data.StockBasedCompensation,
        ChangeInWorkingCapital = data.ChangeInWorkingCapital,
        AccountsReceivables = data.AccountsReceivables,
        Inventory = data.Inventory,
        AccountsPayables = data.AccountsPayables,
        OtherWorkingCapital = data.OtherWorkingCapital,
        OtherNonCashItems = data.OtherNonCashItems,
        NetCashProvidedByOperatingActivities = data.NetCashProvidedByOperatingActivities,
        InvestmentsInPropertyPlantAndEquipment = data.InvestmentsInPropertyPlantAndEquipment,
        AcquisitionsNet = data.AcquisitionsNet,
        PurchasesOfInvestments = data.PurchasesOfInvestments,
        SalesMaturitiesOfInvestments = data.SalesMaturitiesOfInvestments,
        OtherInvestingActivities = data.OtherInvestingActivities,
        NetCashProvidedByInvestingActivities = data.NetCashProvidedByInvestingActivities,
        NetDebtIssuance = data.NetDebtIssuance,
        LongTermNetDebtIssuance = data.LongTermNetDebtIssuance,
        ShortTermNetDebtIssuance = data.ShortTermNetDebtIssuance,
        NetStockIssuance = data.NetStockIssuance,
        NetCommonStockIssuance = data.NetCommonStockIssuance,
        CommonStockIssuance = data.CommonStockIssuance,
        CommonStockRepurchased = data.CommonStockRepurchased,
        NetPreferredStockIssuance = data.NetPreferredStockIssuance,
        NetDividendsPaid = data.NetDividendsPaid,
        CommonDividendsPaid = data.CommonDividendsPaid,
        PreferredDividendsPaid = data.PreferredDividendsPaid,
        OtherFinancingActivities = data.OtherFinancingActivities,
        NetCashProvidedByFinancingActivities = data.NetCashProvidedByFinancingActivities,
        EffectOfForexChangesOnCash = data.EffectOfForexChangesOnCash,
        NetChangeInCash = data.NetChangeInCash,
        CashAtEndOfPeriod = data.CashAtEndOfPeriod,
        CashAtBeginningOfPeriod = data.CashAtBeginningOfPeriod,
        OperatingCashFlow = data.OperatingCashFlow,
        CapitalExpenditure = data.CapitalExpenditure,
        FreeCashFlow = data.FreeCashFlow,
        IncomeTaxesPaid = data.IncomeTaxesPaid,
        InterestPaid = data.InterestPaid,
        CreatedAt = DateTime.UtcNow,
        UpdatedAt = DateTime.UtcNow
    };
}
