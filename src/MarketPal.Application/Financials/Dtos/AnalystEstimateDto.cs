namespace MarketPal.Application.Financials.Dtos;

public record AnalystEstimateDto(
    DateOnly Date,
    string Period,
    int FiscalYear,
    decimal RevenueLow,
    decimal RevenueHigh,
    decimal RevenueAvg,
    decimal EbitdaLow,
    decimal EbitdaHigh,
    decimal EbitdaAvg,
    decimal EbitLow,
    decimal EbitHigh,
    decimal EbitAvg,
    decimal NetIncomeLow,
    decimal NetIncomeHigh,
    decimal NetIncomeAvg,
    // decimal SgaExpenseLow,
    // decimal SgaExpenseHigh,
    // decimal SgaExpenseAvg,
    decimal EpsAvg,
    decimal EpsHigh,
    decimal EpsLow
    // int NumAnalystsRevenue,
    // int NumAnalystsEps
    );
