using MarketPal.Application.Common;
using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Common.Models;
using MarketPal.Application.Common.Models.FmpClient;
using MarketPal.Domain.Financials;
using MediatR;

namespace MarketPal.Application.DataImport.Commands.ImportBulkIncomeStatements;

public class ImportBulkIncomeStatementsHandler : IRequestHandler<ImportBulkIncomeStatementsCommand>
{
    private readonly IFmpClient _fmpClient;
    private readonly IStockRepository _stockRepository;
    private readonly IIncomeStatementRepository _incomeStatementRepository;

    public ImportBulkIncomeStatementsHandler(
        IFmpClient fmpClient,
        IStockRepository stockRepository,
        IIncomeStatementRepository incomeStatementRepository)
    {
        _fmpClient = fmpClient;
        _stockRepository = stockRepository;
        _incomeStatementRepository = incomeStatementRepository;
    }
    
    public async Task Handle(ImportBulkIncomeStatementsCommand request, CancellationToken ct)
    {
        var statements = await _fmpClient.GetBulkIncomeStatementsAsync(request.Year, request.Period, ct);

        if (statements.Count == 0)
            return;

        // Resolve symbols → StockIds
        var tickers = statements.Select(s => s.Symbol.ToUpper()).Distinct().ToList();
        var stocks = await _stockRepository.GetByTickersAsync(tickers, ct);
        var stockByTicker = stocks.ToDictionary(s => s.Ticker.ToUpper());

        // Filter to only statements whose stock exists in our DB
        var matched = statements
            .Where(s => stockByTicker.ContainsKey(s.Symbol.ToUpper()))
            .ToList();

        if (matched.Count == 0)
            return;

        // Check for existing statements to avoid duplicates
        var stockIds = matched.Select(s => stockByTicker[s.Symbol.ToUpper()].Id).Distinct().ToList();
        var dbPeriods = PeriodMapper.ToDbPeriods(request.Period);
        var existing = await _incomeStatementRepository.GetByStockIdsAndPeriodsAsync(
            stockIds, request.Year, dbPeriods, ct);
        var existingKeys = existing.Select(e => (e.StockId, e.FiscalYear, e.Period)).ToHashSet();

        var toInsert = new List<IncomeStatement>();

        foreach (var data in matched)
        {
            var stock = stockByTicker[data.Symbol.ToUpper()];
            var key = (stock.Id, data.FiscalYear, data.Period);

            if (existingKeys.Contains(key))
                continue;

            toInsert.Add(CreateEntity(data, stock.Id));
        }

        if (toInsert.Count == 0)
            return;

        _incomeStatementRepository.AddRange(toInsert);
        await _incomeStatementRepository.SaveChangesAsync(ct);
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