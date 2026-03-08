namespace MarketPal.Application.Financials.Dtos;

public record BalanceSheetDto(
    // Metadata
    DateOnly Date,
    string Period,
    int FiscalYear,
    string ReportedCurrency,

    // Current assets
    decimal CashAndCashEquivalents,
    decimal ShortTermInvestments,
    decimal CashAndShortTermInvestments,
    decimal NetReceivables,
    decimal AccountsReceivables,
    decimal OtherReceivables,
    decimal Inventory,
    decimal Prepaids,
    decimal OtherCurrentAssets,
    decimal TotalCurrentAssets,

    // Non-current assets
    decimal PropertyPlantEquipmentNet,
    decimal Goodwill,
    decimal IntangibleAssets,
    decimal GoodwillAndIntangibleAssets,
    decimal LongTermInvestments,
    decimal TaxAssets,
    decimal OtherNonCurrentAssets,
    decimal TotalNonCurrentAssets,

    // Total assets
    decimal OtherAssets,
    decimal TotalAssets,

    // Current liabilities
    decimal TotalPayables,
    decimal AccountPayables,
    decimal OtherPayables,
    decimal AccruedExpenses,
    decimal ShortTermDebt,
    decimal CapitalLeaseObligationsCurrent,
    decimal TaxPayables,
    decimal DeferredRevenue,
    decimal OtherCurrentLiabilities,
    decimal TotalCurrentLiabilities,

    // Non-current liabilities
    decimal LongTermDebt,
    decimal CapitalLeaseObligationsNonCurrent,
    decimal DeferredRevenueNonCurrent,
    decimal DeferredTaxLiabilitiesNonCurrent,
    decimal OtherNonCurrentLiabilities,
    decimal TotalNonCurrentLiabilities,

    // Total liabilities
    decimal OtherLiabilities,
    decimal CapitalLeaseObligations,
    decimal TotalLiabilities,

    // Stockholders' equity
    decimal TreasuryStock,
    decimal PreferredStock,
    decimal CommonStock,
    decimal RetainedEarnings,
    decimal AdditionalPaidInCapital,
    decimal AccumulatedOtherComprehensiveIncomeLoss,
    decimal OtherTotalStockholdersEquity,
    decimal TotalStockholdersEquity,
    decimal TotalEquity,
    decimal MinorityInterest,
    decimal TotalLiabilitiesAndTotalEquity,

    // Derived totals
    decimal TotalInvestments,
    decimal TotalDebt,
    decimal NetDebt
);
