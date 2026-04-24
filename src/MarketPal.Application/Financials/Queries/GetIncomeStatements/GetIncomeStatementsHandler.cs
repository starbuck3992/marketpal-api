using MarketPal.Application.Common;
using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Financials.Dtos;
using MediatR;

namespace MarketPal.Application.Financials.Queries.GetIncomeStatements;

public class GetIncomeStatementsHandler(
    IStockRepository stockRepository,
    IIncomeStatementRepository incomeStatementRepository)
    : IRequestHandler<GetIncomeStatementsQuery, GetIncomeStatementsResult>
{
    private static readonly HashSet<string> ValidPeriods = ["Q1", "Q2", "Q3", "Q4", "FY", "quarter"];

    public async Task<GetIncomeStatementsResult> Handle(GetIncomeStatementsQuery request, CancellationToken ct)
    {
        var periodUpper = request.Period.ToUpper();

        if (!ValidPeriods.Contains(request.Period.ToLower() == "quarter" ? "quarter" : periodUpper))
            return new GetIncomeStatementsResult(true, false, []);

        var stock = await stockRepository.GetByTickerAsync(request.Ticker, ct);
        if (stock is null)
            return new GetIncomeStatementsResult(false, true, []);

        var periods = request.Period.ToLower() == "quarter"
            ? ["Q1", "Q2", "Q3", "Q4"]
            : new List<string> { periodUpper };

        // Fetch extra records for YoY growth calculation (1 extra FY or 4 extra quarters)
        var extraRecords = periods.Contains("FY") ? 1 : 4;
        var statements = await incomeStatementRepository.GetByStockIdAsync(
            stock.Id, request.Limit + extraRecords, periods, ct);

        var dtos = YoyGrowthCalculator.WithGrowth(
            statements,
            s => new IncomeStatementDto(
            Date: s.Date,
            Period: s.Period,
            FiscalYear: s.FiscalYear,
            ReportedCurrency: s.ReportedCurrency,
            Revenue: s.Revenue,
            CostOfRevenue: s.CostOfRevenue,
            GrossProfit: s.GrossProfit,
            ResearchAndDevelopmentExpenses: s.ResearchAndDevelopmentExpenses,
            GeneralAndAdministrativeExpenses: s.GeneralAndAdministrativeExpenses,
            SellingAndMarketingExpenses: s.SellingAndMarketingExpenses,
            SellingGeneralAndAdministrativeExpenses: s.SellingGeneralAndAdministrativeExpenses,
            OtherExpenses: s.OtherExpenses,
            OperatingExpenses: s.OperatingExpenses,
            CostAndExpenses: s.CostAndExpenses,
            NetInterestIncome: s.NetInterestIncome,
            InterestIncome: s.InterestIncome,
            InterestExpense: s.InterestExpense,
            DepreciationAndAmortization: s.DepreciationAndAmortization,
            Ebitda: s.Ebitda,
            Ebit: s.Ebit,
            NonOperatingIncomeExcludingInterest: s.NonOperatingIncomeExcludingInterest,
            OperatingIncome: s.OperatingIncome,
            TotalOtherIncomeExpensesNet: s.TotalOtherIncomeExpensesNet,
            IncomeBeforeTax: s.IncomeBeforeTax,
            IncomeTaxExpense: s.IncomeTaxExpense,
            NetIncomeFromContinuingOperations: s.NetIncomeFromContinuingOperations,
            NetIncomeFromDiscontinuedOperations: s.NetIncomeFromDiscontinuedOperations,
            OtherAdjustmentsToNetIncome: s.OtherAdjustmentsToNetIncome,
            NetIncome: s.NetIncome,
            NetIncomeDeductions: s.NetIncomeDeductions,
            BottomLineNetIncome: s.BottomLineNetIncome,
            Eps: s.Eps,
            EpsDiluted: s.EpsDiluted,
            WeightedAverageShsOut: s.WeightedAverageShsOut,
            WeightedAverageShsOutDil: s.WeightedAverageShsOutDil
        ),
            s => s.FiscalYear,
            s => s.Period,
            request.Limit);

        PropertyFilter.Apply(dtos, PropertyFilter.Normalize(request.Properties));

        return new GetIncomeStatementsResult(true, true, dtos);
    }
}
