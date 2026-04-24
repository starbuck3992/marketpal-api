namespace MarketPal.Application.Financials.Dtos;

public record IncomeStatementDto(
    // Metadata
    DateOnly Date,
    string Period,
    int FiscalYear,
    string ReportedCurrency,

    // Revenue & costs
    decimal? Revenue,
    decimal? CostOfRevenue,
    decimal? GrossProfit,

    // Operating expenses
    decimal? ResearchAndDevelopmentExpenses,
    decimal? GeneralAndAdministrativeExpenses,
    decimal? SellingAndMarketingExpenses,
    decimal? SellingGeneralAndAdministrativeExpenses,
    decimal? OtherExpenses,
    decimal? OperatingExpenses,
    decimal? CostAndExpenses,

    // Interest
    decimal? NetInterestIncome,
    decimal? InterestIncome,
    decimal? InterestExpense,

    // Earnings metrics
    decimal? DepreciationAndAmortization,
    decimal? Ebitda,
    decimal? Ebit,

    // Operating & non-operating income
    decimal? NonOperatingIncomeExcludingInterest,
    decimal? OperatingIncome,
    decimal? TotalOtherIncomeExpensesNet,

    // Tax & net income
    decimal? IncomeBeforeTax,
    decimal? IncomeTaxExpense,
    decimal? NetIncomeFromContinuingOperations,
    decimal? NetIncomeFromDiscontinuedOperations,
    decimal? OtherAdjustmentsToNetIncome,
    decimal? NetIncome,
    decimal? NetIncomeDeductions,
    decimal? BottomLineNetIncome,

    // Per-share data
    decimal? Eps,
    decimal? EpsDiluted,
    decimal? WeightedAverageShsOut,
    decimal? WeightedAverageShsOutDil,

    // YoY Growth (%)
    decimal? RevenueYoyGrowth = null,
    decimal? CostOfRevenueYoyGrowth = null,
    decimal? GrossProfitYoyGrowth = null,
    decimal? ResearchAndDevelopmentExpensesYoyGrowth = null,
    decimal? GeneralAndAdministrativeExpensesYoyGrowth = null,
    decimal? SellingAndMarketingExpensesYoyGrowth = null,
    decimal? SellingGeneralAndAdministrativeExpensesYoyGrowth = null,
    decimal? OtherExpensesYoyGrowth = null,
    decimal? OperatingExpensesYoyGrowth = null,
    decimal? CostAndExpensesYoyGrowth = null,
    decimal? NetInterestIncomeYoyGrowth = null,
    decimal? InterestIncomeYoyGrowth = null,
    decimal? InterestExpenseYoyGrowth = null,
    decimal? DepreciationAndAmortizationYoyGrowth = null,
    decimal? EbitdaYoyGrowth = null,
    decimal? EbitYoyGrowth = null,
    decimal? NonOperatingIncomeExcludingInterestYoyGrowth = null,
    decimal? OperatingIncomeYoyGrowth = null,
    decimal? TotalOtherIncomeExpensesNetYoyGrowth = null,
    decimal? IncomeBeforeTaxYoyGrowth = null,
    decimal? IncomeTaxExpenseYoyGrowth = null,
    decimal? NetIncomeFromContinuingOperationsYoyGrowth = null,
    decimal? NetIncomeFromDiscontinuedOperationsYoyGrowth = null,
    decimal? OtherAdjustmentsToNetIncomeYoyGrowth = null,
    decimal? NetIncomeYoyGrowth = null,
    decimal? NetIncomeDeductionsYoyGrowth = null,
    decimal? BottomLineNetIncomeYoyGrowth = null,
    decimal? EpsYoyGrowth = null,
    decimal? EpsDilutedYoyGrowth = null,
    decimal? WeightedAverageShsOutYoyGrowth = null,
    decimal? WeightedAverageShsOutDilYoyGrowth = null
);
