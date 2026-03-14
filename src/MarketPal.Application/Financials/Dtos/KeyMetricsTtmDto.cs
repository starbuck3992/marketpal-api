namespace MarketPal.Application.Financials.Dtos;

public record KeyMetricsTtmDto(
    // Per-share metrics
    decimal? RevenuePerShare,
    decimal? NetIncomePerShare,
    decimal? OperatingCashFlowPerShare,
    decimal? FreeCashFlowPerShare,
    decimal? CashPerShare,
    decimal? BookValuePerShare,
    decimal? TangibleBookValuePerShare,
    decimal? ShareholdersEquityPerShare,
    decimal? InterestDebtPerShare,
    decimal? CapexPerShare,

    // Valuation ratios
    decimal? PeRatio,
    decimal? PriceToSalesRatio,
    decimal? PbRatio,
    decimal? PtbRatio,
    decimal? EvToSales,
    decimal? EnterpriseValueOverEbitda,
    decimal? EvToOperatingCashFlow,
    decimal? EvToFreeCashFlow,
    decimal? PocfRatio,
    decimal? PfcfRatio,

    // Yield & payout
    decimal? EarningsYield,
    decimal? FreeCashFlowYield,
    decimal? DividendYield,
    decimal? PayoutRatio,

    // Profitability & quality
    decimal? Roic,
    decimal? ReturnOnTangibleAssets,
    decimal? Roe,
    decimal? IncomeQuality,

    // Leverage & liquidity
    decimal? DebtToEquity,
    decimal? DebtToAssets,
    decimal? NetDebtToEbitda,
    decimal? CurrentRatio,
    decimal? InterestCoverage,

    // Efficiency / turnover
    decimal? DaysSalesOutstanding,
    decimal? DaysPayablesOutstanding,
    decimal? DaysOfInventoryOnHand,
    decimal? ReceivablesTurnover,
    decimal? PayablesTurnover,
    decimal? InventoryTurnover,

    // Absolute value metrics
    decimal? MarketCap,
    decimal? EnterpriseValue,
    decimal? WorkingCapital,
    decimal? TangibleAssetValue,
    decimal? NetCurrentAssetValue,
    decimal? GrahamNumber,
    decimal? GrahamNetNet
);