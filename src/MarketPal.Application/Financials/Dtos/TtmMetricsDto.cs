using MarketPal.Domain.Financials;

namespace MarketPal.Application.Financials.Dtos;

/// <summary>
/// Unified trailing-twelve-month metrics for a stock — a flat merge of <see cref="KeyMetricsTtm"/>
/// and <see cref="RatiosTtm"/> plus a few server-computed derived values. Flat (not nested) so the
/// <c>PropertyFilter</c> mechanism can null out unrequested fields by name via the ?properties param.
///
/// CurrentRatio and EnterpriseValue exist on both source tables (same value); they're included once,
/// taken from whichever source has a value.
///
/// Derived fields (computed in <see cref="FromEntities"/>):
///   Ebitda    = EnterpriseValue / EvToEbitda
///   NetDebt   = EnterpriseValue - MarketCap
///   GrossDebt = DebtToMarketCap * MarketCap
///   Equity    = MarketCap / PriceToBookRatio
/// Any null input (or divide-by-zero) yields a null derived value.
/// </summary>
public record TtmMetricsDto(
    // ── Derived (computed) ───────────────────────────────────────────────
    decimal? Ebitda,
    decimal? Equity,
    decimal? NetDebt,
    decimal? GrossDebt,

    // ── Shared (present on both source tables) ───────────────────────────
    decimal? EnterpriseValue,
    decimal? CurrentRatio,

    // ── Key metrics ──────────────────────────────────────────────────────
    decimal? MarketCap,
    decimal? EvToSales,
    decimal? EvToOperatingCashFlow,
    decimal? EvToFreeCashFlow,
    decimal? EvToEbitda,
    decimal? NetDebtToEbitda,
    decimal? IncomeQuality,
    decimal? GrahamNumber,
    decimal? GrahamNetNet,
    decimal? TaxBurden,
    decimal? InterestBurden,
    decimal? WorkingCapital,
    decimal? InvestedCapital,
    decimal? ReturnOnAssets,
    decimal? OperatingReturnOnAssets,
    decimal? ReturnOnTangibleAssets,
    decimal? ReturnOnEquity,
    decimal? ReturnOnInvestedCapital,
    decimal? ReturnOnCapitalEmployed,
    decimal? EarningsYield,
    decimal? FreeCashFlowYield,
    decimal? CapexToOperatingCashFlow,
    decimal? CapexToDepreciation,
    decimal? CapexToRevenue,
    decimal? SgaToRevenue,
    decimal? RndToRevenue,
    decimal? StockBasedCompensationToRevenue,
    decimal? IntangiblesToTotalAssets,
    decimal? AverageReceivables,
    decimal? AveragePayables,
    decimal? AverageInventory,
    decimal? DaysOfSalesOutstanding,
    decimal? DaysOfPayablesOutstanding,
    decimal? DaysOfInventoryOutstanding,
    decimal? OperatingCycle,
    decimal? CashConversionCycle,
    decimal? FreeCashFlowToEquity,
    decimal? FreeCashFlowToFirm,
    decimal? TangibleAssetValue,
    decimal? NetCurrentAssetValue,

    // ── Ratios ───────────────────────────────────────────────────────────
    decimal? GrossProfitMargin,
    decimal? EbitMargin,
    decimal? EbitdaMargin,
    decimal? OperatingProfitMargin,
    decimal? PretaxProfitMargin,
    decimal? ContinuousOperationsProfitMargin,
    decimal? NetProfitMargin,
    decimal? BottomLineProfitMargin,
    decimal? ReceivablesTurnover,
    decimal? PayablesTurnover,
    decimal? InventoryTurnover,
    decimal? FixedAssetTurnover,
    decimal? AssetTurnover,
    decimal? QuickRatio,
    decimal? SolvencyRatio,
    decimal? CashRatio,
    decimal? PriceToEarningsRatio,
    decimal? PriceToEarningsGrowthRatio,
    decimal? ForwardPriceToEarningsGrowthRatio,
    decimal? PriceToBookRatio,
    decimal? PriceToSalesRatio,
    decimal? PriceToFreeCashFlowRatio,
    decimal? PriceToOperatingCashFlowRatio,
    decimal? DebtToAssetsRatio,
    decimal? DebtToEquityRatio,
    decimal? DebtToCapitalRatio,
    decimal? LongTermDebtToCapitalRatio,
    decimal? FinancialLeverageRatio,
    decimal? WorkingCapitalTurnoverRatio,
    decimal? OperatingCashFlowRatio,
    decimal? OperatingCashFlowSalesRatio,
    decimal? FreeCashFlowOperatingCashFlowRatio,
    decimal? DebtServiceCoverageRatio,
    decimal? InterestCoverageRatio,
    decimal? ShortTermOperatingCashFlowCoverageRatio,
    decimal? OperatingCashFlowCoverageRatio,
    decimal? CapitalExpenditureCoverageRatio,
    decimal? DividendPaidAndCapexCoverageRatio,
    decimal? DividendPayoutRatio,
    decimal? DividendYield,
    decimal? DividendPerShare,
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
    decimal? NetIncomePerEbt,
    decimal? EbtPerEbit,
    decimal? PriceToFairValue,
    decimal? DebtToMarketCap,
    decimal? EffectiveTaxRate,
    decimal? EnterpriseValueMultiple
)
{
    /// <summary>
    /// Builds the merged DTO from the two TTM entities (either may be null if that table has no
    /// row for the stock). Per-field values come from their source; derived values are computed
    /// from whatever inputs are available, falling back to null.
    /// </summary>
    public static TtmMetricsDto FromEntities(KeyMetricsTtm? km, RatiosTtm? r)
    {
        var marketCap = km?.MarketCap;
        var enterpriseValue = km?.EnterpriseValue ?? r?.EnterpriseValue;

        return new TtmMetricsDto(
            // Derived
            Ebitda: Divide(enterpriseValue, km?.EvToEbitda),
            Equity: Divide(marketCap, r?.PriceToBookRatio),
            NetDebt: enterpriseValue is { } ev && marketCap is { } mc ? ev - mc : null,
            GrossDebt: r?.DebtToMarketCap is { } dmc && marketCap is { } mc2 ? dmc * mc2 : null,

            // Shared
            EnterpriseValue: enterpriseValue,
            CurrentRatio: km?.CurrentRatio ?? r?.CurrentRatio,

            // Key metrics
            MarketCap: marketCap,
            EvToSales: km?.EvToSales,
            EvToOperatingCashFlow: km?.EvToOperatingCashFlow,
            EvToFreeCashFlow: km?.EvToFreeCashFlow,
            EvToEbitda: km?.EvToEbitda,
            NetDebtToEbitda: km?.NetDebtToEbitda,
            IncomeQuality: km?.IncomeQuality,
            GrahamNumber: km?.GrahamNumber,
            GrahamNetNet: km?.GrahamNetNet,
            TaxBurden: km?.TaxBurden,
            InterestBurden: km?.InterestBurden,
            WorkingCapital: km?.WorkingCapital,
            InvestedCapital: km?.InvestedCapital,
            ReturnOnAssets: km?.ReturnOnAssets,
            OperatingReturnOnAssets: km?.OperatingReturnOnAssets,
            ReturnOnTangibleAssets: km?.ReturnOnTangibleAssets,
            ReturnOnEquity: km?.ReturnOnEquity,
            ReturnOnInvestedCapital: km?.ReturnOnInvestedCapital,
            ReturnOnCapitalEmployed: km?.ReturnOnCapitalEmployed,
            EarningsYield: km?.EarningsYield,
            FreeCashFlowYield: km?.FreeCashFlowYield,
            CapexToOperatingCashFlow: km?.CapexToOperatingCashFlow,
            CapexToDepreciation: km?.CapexToDepreciation,
            CapexToRevenue: km?.CapexToRevenue,
            SgaToRevenue: km?.SgaToRevenue,
            RndToRevenue: km?.RndToRevenue,
            StockBasedCompensationToRevenue: km?.StockBasedCompensationToRevenue,
            IntangiblesToTotalAssets: km?.IntangiblesToTotalAssets,
            AverageReceivables: km?.AverageReceivables,
            AveragePayables: km?.AveragePayables,
            AverageInventory: km?.AverageInventory,
            DaysOfSalesOutstanding: km?.DaysOfSalesOutstanding,
            DaysOfPayablesOutstanding: km?.DaysOfPayablesOutstanding,
            DaysOfInventoryOutstanding: km?.DaysOfInventoryOutstanding,
            OperatingCycle: km?.OperatingCycle,
            CashConversionCycle: km?.CashConversionCycle,
            FreeCashFlowToEquity: km?.FreeCashFlowToEquity,
            FreeCashFlowToFirm: km?.FreeCashFlowToFirm,
            TangibleAssetValue: km?.TangibleAssetValue,
            NetCurrentAssetValue: km?.NetCurrentAssetValue,

            // Ratios
            GrossProfitMargin: r?.GrossProfitMargin,
            EbitMargin: r?.EbitMargin,
            EbitdaMargin: r?.EbitdaMargin,
            OperatingProfitMargin: r?.OperatingProfitMargin,
            PretaxProfitMargin: r?.PretaxProfitMargin,
            ContinuousOperationsProfitMargin: r?.ContinuousOperationsProfitMargin,
            NetProfitMargin: r?.NetProfitMargin,
            BottomLineProfitMargin: r?.BottomLineProfitMargin,
            ReceivablesTurnover: r?.ReceivablesTurnover,
            PayablesTurnover: r?.PayablesTurnover,
            InventoryTurnover: r?.InventoryTurnover,
            FixedAssetTurnover: r?.FixedAssetTurnover,
            AssetTurnover: r?.AssetTurnover,
            QuickRatio: r?.QuickRatio,
            SolvencyRatio: r?.SolvencyRatio,
            CashRatio: r?.CashRatio,
            PriceToEarningsRatio: r?.PriceToEarningsRatio,
            PriceToEarningsGrowthRatio: r?.PriceToEarningsGrowthRatio,
            ForwardPriceToEarningsGrowthRatio: r?.ForwardPriceToEarningsGrowthRatio,
            PriceToBookRatio: r?.PriceToBookRatio,
            PriceToSalesRatio: r?.PriceToSalesRatio,
            PriceToFreeCashFlowRatio: r?.PriceToFreeCashFlowRatio,
            PriceToOperatingCashFlowRatio: r?.PriceToOperatingCashFlowRatio,
            DebtToAssetsRatio: r?.DebtToAssetsRatio,
            DebtToEquityRatio: r?.DebtToEquityRatio,
            DebtToCapitalRatio: r?.DebtToCapitalRatio,
            LongTermDebtToCapitalRatio: r?.LongTermDebtToCapitalRatio,
            FinancialLeverageRatio: r?.FinancialLeverageRatio,
            WorkingCapitalTurnoverRatio: r?.WorkingCapitalTurnoverRatio,
            OperatingCashFlowRatio: r?.OperatingCashFlowRatio,
            OperatingCashFlowSalesRatio: r?.OperatingCashFlowSalesRatio,
            FreeCashFlowOperatingCashFlowRatio: r?.FreeCashFlowOperatingCashFlowRatio,
            DebtServiceCoverageRatio: r?.DebtServiceCoverageRatio,
            InterestCoverageRatio: r?.InterestCoverageRatio,
            ShortTermOperatingCashFlowCoverageRatio: r?.ShortTermOperatingCashFlowCoverageRatio,
            OperatingCashFlowCoverageRatio: r?.OperatingCashFlowCoverageRatio,
            CapitalExpenditureCoverageRatio: r?.CapitalExpenditureCoverageRatio,
            DividendPaidAndCapexCoverageRatio: r?.DividendPaidAndCapexCoverageRatio,
            DividendPayoutRatio: r?.DividendPayoutRatio,
            DividendYield: r?.DividendYield,
            DividendPerShare: r?.DividendPerShare,
            RevenuePerShare: r?.RevenuePerShare,
            NetIncomePerShare: r?.NetIncomePerShare,
            InterestDebtPerShare: r?.InterestDebtPerShare,
            CashPerShare: r?.CashPerShare,
            BookValuePerShare: r?.BookValuePerShare,
            TangibleBookValuePerShare: r?.TangibleBookValuePerShare,
            ShareholdersEquityPerShare: r?.ShareholdersEquityPerShare,
            OperatingCashFlowPerShare: r?.OperatingCashFlowPerShare,
            CapexPerShare: r?.CapexPerShare,
            FreeCashFlowPerShare: r?.FreeCashFlowPerShare,
            NetIncomePerEbt: r?.NetIncomePerEbt,
            EbtPerEbit: r?.EbtPerEbit,
            PriceToFairValue: r?.PriceToFairValue,
            DebtToMarketCap: r?.DebtToMarketCap,
            EffectiveTaxRate: r?.EffectiveTaxRate,
            EnterpriseValueMultiple: r?.EnterpriseValueMultiple
        );
    }

    private static decimal? Divide(decimal? numerator, decimal? denominator) =>
        numerator is { } n && denominator is { } d && d != 0 ? n / d : null;
}
