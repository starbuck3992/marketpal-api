using System.Diagnostics;
using MarketPal.Application.Common;
using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Common.Models;
using MarketPal.Application.Common.Models.FmpClient;
using MarketPal.Domain.Financials;
using MediatR;
using Microsoft.Extensions.Logging;

namespace MarketPal.Application.DataImport.Commands.ImportBulkIncomeStatements;

public class ImportBulkIncomeStatementsHandler : IRequestHandler<ImportBulkIncomeStatementsCommand>
{
    private readonly IFmpClient _fmpClient;
    private readonly IStockRepository _stockRepository;
    private readonly IIncomeStatementRepository _incomeStatementRepository;
    private readonly ILogger<ImportBulkIncomeStatementsHandler> _logger;

    public ImportBulkIncomeStatementsHandler(
        IFmpClient fmpClient,
        IStockRepository stockRepository,
        IIncomeStatementRepository incomeStatementRepository,
        ILogger<ImportBulkIncomeStatementsHandler> logger)
    {
        _fmpClient = fmpClient;
        _stockRepository = stockRepository;
        _incomeStatementRepository = incomeStatementRepository;
        _logger = logger;
    }

    public async Task Handle(ImportBulkIncomeStatementsCommand request, CancellationToken ct)
    {
        _logger.LogInformation("ImportBulkIncomeStatements started — year={Year}, period={Period}", request.Year, request.Period);
        var sw = Stopwatch.StartNew();

        var statements = await _fmpClient.GetBulkIncomeStatementsAsync(request.Year, request.Period, ct);

        if (statements.Count == 0)
        {
            _logger.LogWarning("ImportBulkIncomeStatements: no data returned from FMP");
            return;
        }

        var tickers = statements.Select(s => s.Symbol.ToUpper()).Distinct().ToList();
        var tickerIdMap = await _stockRepository.GetTickerIdMapAsync(tickers, ct);

        var matched = statements
            .Where(s => tickerIdMap.ContainsKey(s.Symbol.ToUpper()))
            .ToList();

        if (matched.Count == 0)
        {
            _logger.LogWarning("ImportBulkIncomeStatements: no matching stocks found");
            return;
        }

        var stockIds = matched.Select(s => tickerIdMap[s.Symbol.ToUpper()]).Distinct().ToList();
        var dbPeriods = PeriodMapper.ToDbPeriods(request.Period);
        var existing = await _incomeStatementRepository.GetExistingKeysWithHashAsync(
            stockIds, request.Year, dbPeriods, ct);

        var toInsert = new List<IncomeStatement>();
        var toUpdate = new List<IncomeStatement>();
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
                "ImportBulkIncomeStatements: all {Matched} matched records unchanged — completed in {ElapsedMs}ms",
                matched.Count, sw.ElapsedMilliseconds);
            return;
        }

        const int batchSize = 2000;
        await SaveInBatchesAsync(toInsert, batchSize, isUpdate: false, ct);
        await SaveInBatchesAsync(toUpdate, batchSize, isUpdate: true, ct);

        sw.Stop();
        _logger.LogInformation(
            "ImportBulkIncomeStatements: fetched {Fetched}, matched {Matched}, inserted {Inserted}, updated {Updated}, unchanged {Unchanged} — completed in {ElapsedMs}ms",
            statements.Count, matched.Count, toInsert.Count, toUpdate.Count, unchanged, sw.ElapsedMilliseconds);
    }

    private async Task SaveInBatchesAsync(List<IncomeStatement> entities, int batchSize, bool isUpdate, CancellationToken ct)
    {
        if (entities.Count == 0) return;

        var totalBatches = (entities.Count + batchSize - 1) / batchSize;
        var verb = isUpdate ? "updated" : "inserted";

        for (var i = 0; i < entities.Count; i += batchSize)
        {
            var batch = entities.Skip(i).Take(batchSize).ToList();
            if (isUpdate)
                _incomeStatementRepository.UpdateRange(batch);
            else
                _incomeStatementRepository.AddRange(batch);

            await _incomeStatementRepository.SaveChangesAsync(ct);
            _incomeStatementRepository.ClearChangeTracker();

            _logger.LogInformation("ImportBulkIncomeStatements: {Verb} batch {BatchNum}/{TotalBatches} ({BatchCount} records)",
                verb, i / batchSize + 1, totalBatches, batch.Count);
        }
    }

    private static IncomeStatement CreateEntity(FmpIncomeStatementData data, Guid stockId) => new()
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
        Revenue = data.Revenue,
        CostOfRevenue = data.CostOfRevenue,
        GrossProfit = data.GrossProfit,
        ResearchAndDevelopmentExpenses = data.ResearchAndDevelopmentExpenses,
        GeneralAndAdministrativeExpenses = data.GeneralAndAdministrativeExpenses,
        SellingAndMarketingExpenses = data.SellingAndMarketingExpenses,
        SellingGeneralAndAdministrativeExpenses = data.SellingGeneralAndAdministrativeExpenses,
        OtherExpenses = data.OtherExpenses,
        OperatingExpenses = data.OperatingExpenses,
        CostAndExpenses = data.CostAndExpenses,
        NetInterestIncome = data.NetInterestIncome,
        InterestIncome = data.InterestIncome,
        InterestExpense = data.InterestExpense,
        DepreciationAndAmortization = data.DepreciationAndAmortization,
        Ebitda = data.Ebitda,
        Ebit = data.Ebit,
        NonOperatingIncomeExcludingInterest = data.NonOperatingIncomeExcludingInterest,
        OperatingIncome = data.OperatingIncome,
        TotalOtherIncomeExpensesNet = data.TotalOtherIncomeExpensesNet,
        IncomeBeforeTax = data.IncomeBeforeTax,
        IncomeTaxExpense = data.IncomeTaxExpense,
        NetIncomeFromContinuingOperations = data.NetIncomeFromContinuingOperations,
        NetIncomeFromDiscontinuedOperations = data.NetIncomeFromDiscontinuedOperations,
        OtherAdjustmentsToNetIncome = data.OtherAdjustmentsToNetIncome,
        NetIncome = data.NetIncome,
        NetIncomeDeductions = data.NetIncomeDeductions,
        BottomLineNetIncome = data.BottomLineNetIncome,
        Eps = data.Eps,
        EpsDiluted = data.EpsDiluted,
        WeightedAverageShsOut = data.WeightedAverageShsOut,
        WeightedAverageShsOutDil = data.WeightedAverageShsOutDil,
        CreatedAt = DateTime.UtcNow,
        UpdatedAt = DateTime.UtcNow
    };
}
