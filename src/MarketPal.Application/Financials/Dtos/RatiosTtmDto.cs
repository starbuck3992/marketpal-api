using MarketPal.Domain.Financials;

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
)
{
    /// <summary>
    /// Maps a <see cref="RatiosTtm"/> entity to the DTO. Shared by the single-ticker
    /// and batch handlers so the field list lives in one place.
    /// </summary>
    public static RatiosTtmDto FromEntity(RatiosTtm r) => new(
        GrossProfitMargin: r.GrossProfitMargin,
        EbitMargin: r.EbitMargin,
        EbitdaMargin: r.EbitdaMargin,
        OperatingProfitMargin: r.OperatingProfitMargin,
        PretaxProfitMargin: r.PretaxProfitMargin,
        ContinuousOperationsProfitMargin: r.ContinuousOperationsProfitMargin,
        NetProfitMargin: r.NetProfitMargin,
        BottomLineProfitMargin: r.BottomLineProfitMargin,
        ReceivablesTurnover: r.ReceivablesTurnover,
        PayablesTurnover: r.PayablesTurnover,
        InventoryTurnover: r.InventoryTurnover,
        FixedAssetTurnover: r.FixedAssetTurnover,
        AssetTurnover: r.AssetTurnover,
        CurrentRatio: r.CurrentRatio,
        QuickRatio: r.QuickRatio,
        SolvencyRatio: r.SolvencyRatio,
        CashRatio: r.CashRatio,
        PriceToEarningsRatio: r.PriceToEarningsRatio,
        PriceToEarningsGrowthRatio: r.PriceToEarningsGrowthRatio,
        ForwardPriceToEarningsGrowthRatio: r.ForwardPriceToEarningsGrowthRatio,
        PriceToBookRatio: r.PriceToBookRatio,
        PriceToSalesRatio: r.PriceToSalesRatio,
        PriceToFreeCashFlowRatio: r.PriceToFreeCashFlowRatio,
        PriceToOperatingCashFlowRatio: r.PriceToOperatingCashFlowRatio,
        DebtToAssetsRatio: r.DebtToAssetsRatio,
        DebtToEquityRatio: r.DebtToEquityRatio,
        DebtToCapitalRatio: r.DebtToCapitalRatio,
        LongTermDebtToCapitalRatio: r.LongTermDebtToCapitalRatio,
        FinancialLeverageRatio: r.FinancialLeverageRatio,
        WorkingCapitalTurnoverRatio: r.WorkingCapitalTurnoverRatio,
        OperatingCashFlowRatio: r.OperatingCashFlowRatio,
        OperatingCashFlowSalesRatio: r.OperatingCashFlowSalesRatio,
        FreeCashFlowOperatingCashFlowRatio: r.FreeCashFlowOperatingCashFlowRatio,
        DebtServiceCoverageRatio: r.DebtServiceCoverageRatio,
        InterestCoverageRatio: r.InterestCoverageRatio,
        ShortTermOperatingCashFlowCoverageRatio: r.ShortTermOperatingCashFlowCoverageRatio,
        OperatingCashFlowCoverageRatio: r.OperatingCashFlowCoverageRatio,
        CapitalExpenditureCoverageRatio: r.CapitalExpenditureCoverageRatio,
        DividendPaidAndCapexCoverageRatio: r.DividendPaidAndCapexCoverageRatio,
        DividendPayoutRatio: r.DividendPayoutRatio,
        DividendYield: r.DividendYield,
        DividendPerShare: r.DividendPerShare,
        EnterpriseValue: r.EnterpriseValue,
        RevenuePerShare: r.RevenuePerShare,
        NetIncomePerShare: r.NetIncomePerShare,
        InterestDebtPerShare: r.InterestDebtPerShare,
        CashPerShare: r.CashPerShare,
        BookValuePerShare: r.BookValuePerShare,
        TangibleBookValuePerShare: r.TangibleBookValuePerShare,
        ShareholdersEquityPerShare: r.ShareholdersEquityPerShare,
        OperatingCashFlowPerShare: r.OperatingCashFlowPerShare,
        CapexPerShare: r.CapexPerShare,
        FreeCashFlowPerShare: r.FreeCashFlowPerShare,
        NetIncomePerEbt: r.NetIncomePerEbt,
        EbtPerEbit: r.EbtPerEbit,
        PriceToFairValue: r.PriceToFairValue,
        DebtToMarketCap: r.DebtToMarketCap,
        EffectiveTaxRate: r.EffectiveTaxRate,
        EnterpriseValueMultiple: r.EnterpriseValueMultiple
    );
}
