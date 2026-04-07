namespace MarketPal.Application.Common.Models.FmpClient;

public record FmpKeyMetricsData(
    string Symbol,
    DateTime Date,
    int FiscalYear,
    string Period,
    string ReportedCurrency,

    // Enterprise value & multiples
    decimal MarketCap,
    decimal EnterpriseValue,
    decimal EvToSales,
    decimal EvToOperatingCashFlow,
    decimal EvToFreeCashFlow,
    decimal EvToEbitda,
    decimal NetDebtToEbitda,

    // Liquidity
    decimal CurrentRatio,

    // Quality
    decimal IncomeQuality,

    // Graham
    decimal GrahamNumber,
    decimal GrahamNetNet,

    // Tax & interest burden
    decimal TaxBurden,
    decimal InterestBurden,

    // Capital
    decimal WorkingCapital,
    decimal InvestedCapital,

    // Returns
    decimal ReturnOnAssets,
    decimal OperatingReturnOnAssets,
    decimal ReturnOnTangibleAssets,
    decimal ReturnOnEquity,
    decimal ReturnOnInvestedCapital,
    decimal ReturnOnCapitalEmployed,

    // Yields
    decimal EarningsYield,
    decimal FreeCashFlowYield,

    // Capex ratios
    decimal CapexToOperatingCashFlow,
    decimal CapexToDepreciation,
    decimal CapexToRevenue,

    // Revenue ratios
    decimal SgaToRevenue,
    decimal RndToRevenue,
    decimal StockBasedCompensationToRevenue,
    decimal IntangiblesToTotalAssets,

    // Averages
    decimal AverageReceivables,
    decimal AveragePayables,
    decimal AverageInventory,

    // Efficiency / turnover
    decimal DaysOfSalesOutstanding,
    decimal DaysOfPayablesOutstanding,
    decimal DaysOfInventoryOutstanding,
    decimal OperatingCycle,
    decimal CashConversionCycle,

    // Cash flow
    decimal FreeCashFlowToEquity,
    decimal FreeCashFlowToFirm,

    // Asset values
    decimal TangibleAssetValue,
    decimal NetCurrentAssetValue
);
