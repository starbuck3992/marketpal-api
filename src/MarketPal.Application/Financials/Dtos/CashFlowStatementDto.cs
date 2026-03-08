namespace MarketPal.Application.Financials.Dtos;

public record CashFlowStatementDto(
    // Metadata
    DateOnly Date,
    string Period,
    int FiscalYear,
    string ReportedCurrency,

    // Operating activities
    decimal NetIncome,
    decimal DepreciationAndAmortization,
    decimal DeferredIncomeTax,
    decimal StockBasedCompensation,
    decimal ChangeInWorkingCapital,
    decimal AccountsReceivables,
    decimal Inventory,
    decimal AccountsPayables,
    decimal OtherWorkingCapital,
    decimal OtherNonCashItems,
    decimal NetCashProvidedByOperatingActivities,

    // Investing activities
    decimal InvestmentsInPropertyPlantAndEquipment,
    decimal AcquisitionsNet,
    decimal PurchasesOfInvestments,
    decimal SalesMaturitiesOfInvestments,
    decimal OtherInvestingActivities,
    decimal NetCashProvidedByInvestingActivities,

    // Financing activities
    decimal NetDebtIssuance,
    decimal LongTermNetDebtIssuance,
    decimal ShortTermNetDebtIssuance,
    decimal NetStockIssuance,
    decimal NetCommonStockIssuance,
    decimal CommonStockIssuance,
    decimal CommonStockRepurchased,
    decimal NetPreferredStockIssuance,
    decimal NetDividendsPaid,
    decimal CommonDividendsPaid,
    decimal PreferredDividendsPaid,
    decimal OtherFinancingActivities,
    decimal NetCashProvidedByFinancingActivities,

    // Cash summary
    decimal EffectOfForexChangesOnCash,
    decimal NetChangeInCash,
    decimal CashAtEndOfPeriod,
    decimal CashAtBeginningOfPeriod,
    decimal OperatingCashFlow,
    decimal CapitalExpenditure,
    decimal FreeCashFlow,
    decimal IncomeTaxesPaid,
    decimal InterestPaid
);
