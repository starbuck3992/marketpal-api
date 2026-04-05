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
        var stocks = await _stockRepository.GetByTickersAsync(tickers, ct);
        var stockByTicker = stocks.ToDictionary(s => s.Ticker.ToUpper());

        var matched = statements
            .Where(s => stockByTicker.ContainsKey(s.Symbol.ToUpper()))
            .ToList();

        if (matched.Count == 0)
        {
            _logger.LogWarning("ImportBulkCashFlowStatements: no matching stocks found");
            return;
        }

        var stockIds = matched.Select(s => stockByTicker[s.Symbol.ToUpper()].Id).Distinct().ToList();
        var dbPeriods = PeriodMapper.ToDbPeriods(request.Period);
        var existing = await _cashFlowStatementRepository.GetByStockIdsAndPeriodsAsync(stockIds, request.Year, dbPeriods, ct);
        var existingKeys = existing.Select(e => (e.StockId, e.FiscalYear, e.Period)).ToHashSet();

        var toInsert = new List<CashFlowStatement>();

        foreach (var data in matched)
        {
            var stock = stockByTicker[data.Symbol.ToUpper()];
            var key = (stock.Id, data.FiscalYear, data.Period);

            if (existingKeys.Contains(key))
                continue;

            toInsert.Add(CreateEntity(data, stock.Id));
        }

        if (toInsert.Count == 0)
        {
            sw.Stop();
            _logger.LogInformation("ImportBulkCashFlowStatements: all {Matched} matched records already exist, nothing to insert — completed in {ElapsedMs}ms",
                matched.Count, sw.ElapsedMilliseconds);
            return;
        }

        const int batchSize = 5000;
        for (var i = 0; i < toInsert.Count; i += batchSize)
        {
            var batch = toInsert.Skip(i).Take(batchSize).ToList();
            _cashFlowStatementRepository.AddRange(batch);
            await _cashFlowStatementRepository.SaveChangesAsync(ct);
            _logger.LogInformation("ImportBulkCashFlowStatements: saved batch {BatchNum}/{TotalBatches} ({BatchCount} records)",
                i / batchSize + 1, (toInsert.Count + batchSize - 1) / batchSize, batch.Count);
        }

        sw.Stop();
        _logger.LogInformation("ImportBulkCashFlowStatements: fetched {Fetched}, matched {Matched}, skipped {Skipped} existing, inserted {Inserted} — completed in {ElapsedMs}ms",
            statements.Count, matched.Count, existingKeys.Count, toInsert.Count, sw.ElapsedMilliseconds);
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
