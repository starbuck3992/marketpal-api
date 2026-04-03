namespace MarketPal.Application.Financials.Dtos;

public record RatiosTtmDto(
    // Profitability margins
    decimal? GrossProfitMargin,
    decimal? EbitMargin,
    decimal? EbitdaMargin,
    decimal? OperatingProfitMargin,
    decimal? PretaxProfitMargin,
    decimal? ContinuousOperationsProfitMargin,
    decimal? NetProfitMargin,
    decimal? BottomLineProfitMargin,

    // Efficiency / turnover
    decimal? ReceivablesTurnover,
    decimal? PayablesTurnover,
    decimal? InventoryTurnover,
    decimal? FixedAssetTurnover,
    decimal? AssetTurnover,

    // Liquidity
    decimal? CurrentRatio,
    decimal? QuickRatio,
    decimal? SolvencyRatio,
    decimal? CashRatio,

    // Valuation
    decimal? PriceToEarningsRatio,
    decimal? PriceToEarningsGrowthRatio,
    decimal? ForwardPriceToEarningsGrowthRatio,
    decimal? PriceToBookRatio,
    decimal? PriceToSalesRatio,
    decimal? PriceToFreeCashFlowRatio,
    decimal? PriceToOperatingCashFlowRatio,

    // Leverage
    decimal? DebtToAssetsRatio,
    decimal? DebtToEquityRatio,
    decimal? DebtToCapitalRatio,
    decimal? LongTermDebtToCapitalRatio,
    decimal? FinancialLeverageRatio,

    // Cash flow
    decimal? WorkingCapitalTurnoverRatio,
    decimal? OperatingCashFlowRatio,
    decimal? OperatingCashFlowSalesRatio,
    decimal? FreeCashFlowOperatingCashFlowRatio,
    decimal? DebtServiceCoverageRatio,
    decimal? InterestCoverageRatio,
    decimal? ShortTermOperatingCashFlowCoverageRatio,
    decimal? OperatingCashFlowCoverageRatio,
    decimal? CapitalExpenditureCoverageRatio,

    // Dividend
    decimal? DividendPaidAndCapexCoverageRatio,
    decimal? DividendPayoutRatio,
    decimal? DividendYield,
    decimal? DividendPerShare,

    // Per-share metrics
    decimal? EnterpriseValue,
    decimal? RevenuePerShare,
    decimal? NetIncomePerShare,
    decimal? InterestDebtPerShare,
    decimal? CashPerShare,
    decimal? BookValuePerShare,
    decimal? TangibleBookValuePerShare,
    decimal? ShareholdersEquityPerShare,
    decimal? OperatingCashFlowPerShare,
    decimal? CapexPerShare,
    decimal? FreeCashFlowPerShare,

    // Other
    decimal? NetIncomePerEbt,
    decimal? EbtPerEbit,
    decimal? PriceToFairValue,
    decimal? DebtToMarketCap,
    decimal? EffectiveTaxRate,
    decimal? EnterpriseValueMultiple
);
