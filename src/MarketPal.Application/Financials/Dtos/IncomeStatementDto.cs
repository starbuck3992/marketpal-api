namespace MarketPal.Application.Financials.Dtos;

public record IncomeStatementDto(
    // Metadata
    DateOnly Date,
    string Period,
    int FiscalYear,
    string ReportedCurrency,

    // Revenue & costs
    decimal Revenue,
    decimal CostOfRevenue,
    decimal GrossProfit,

    // Operating expenses
    decimal ResearchAndDevelopmentExpenses,
    decimal GeneralAndAdministrativeExpenses,
    decimal SellingAndMarketingExpenses,
    decimal SellingGeneralAndAdministrativeExpenses,
    decimal OtherExpenses,
    decimal OperatingExpenses,
    decimal CostAndExpenses,

    // Interest
    decimal NetInterestIncome,
    decimal InterestIncome,
    decimal InterestExpense,

    // Earnings metrics
    decimal DepreciationAndAmortization,
    decimal Ebitda,
    decimal Ebit,

    // Operating & non-operating income
    decimal NonOperatingIncomeExcludingInterest,
    decimal OperatingIncome,
    decimal TotalOtherIncomeExpensesNet,

    // Tax & net income
    decimal IncomeBeforeTax,
    decimal IncomeTaxExpense,
    decimal NetIncomeFromContinuingOperations,
    decimal NetIncomeFromDiscontinuedOperations,
    decimal OtherAdjustmentsToNetIncome,
    decimal NetIncome,
    decimal NetIncomeDeductions,
    decimal BottomLineNetIncome,

    // Per-share data
    decimal Eps,
    decimal EpsDiluted,
    decimal WeightedAverageShsOut,
    decimal WeightedAverageShsOutDil
);
