using MarketPal.Domain.Common;
using MarketPal.Domain.Market;

namespace MarketPal.Domain.Financials;

public class Ratios : BaseEntity, IPeriodStatement
{
    public Guid StockId { get; set; }
    public Stock Stock { get; set; } = null!;

    public required DateTime Date { get; set; }
    public required int FiscalYear { get; set; }
    public required string Period { get; set; }
    public required string ReportedCurrency { get; set; }

    // Profitability margins
    public decimal? GrossProfitMargin { get; set; }
    public decimal? EbitMargin { get; set; }
    public decimal? EbitdaMargin { get; set; }
    public decimal? OperatingProfitMargin { get; set; }
    public decimal? PretaxProfitMargin { get; set; }
    public decimal? ContinuousOperationsProfitMargin { get; set; }
    public decimal? NetProfitMargin { get; set; }
    public decimal? BottomLineProfitMargin { get; set; }

    // Efficiency / turnover
    public decimal? ReceivablesTurnover { get; set; }
    public decimal? PayablesTurnover { get; set; }
    public decimal? InventoryTurnover { get; set; }
    public decimal? FixedAssetTurnover { get; set; }
    public decimal? AssetTurnover { get; set; }

    // Liquidity
    public decimal? CurrentRatio { get; set; }
    public decimal? QuickRatio { get; set; }
    public decimal? SolvencyRatio { get; set; }
    public decimal? CashRatio { get; set; }

    // Valuation
    public decimal? PriceToEarningsRatio { get; set; }
    public decimal? PriceToEarningsGrowthRatio { get; set; }
    public decimal? ForwardPriceToEarningsGrowthRatio { get; set; }
    public decimal? PriceToBookRatio { get; set; }
    public decimal? PriceToSalesRatio { get; set; }
    public decimal? PriceToFreeCashFlowRatio { get; set; }
    public decimal? PriceToOperatingCashFlowRatio { get; set; }

    // Leverage
    public decimal? DebtToAssetsRatio { get; set; }
    public decimal? DebtToEquityRatio { get; set; }
    public decimal? DebtToCapitalRatio { get; set; }
    public decimal? LongTermDebtToCapitalRatio { get; set; }
    public decimal? FinancialLeverageRatio { get; set; }

    // Cash flow
    public decimal? WorkingCapitalTurnoverRatio { get; set; }
    public decimal? OperatingCashFlowRatio { get; set; }
    public decimal? OperatingCashFlowSalesRatio { get; set; }
    public decimal? FreeCashFlowOperatingCashFlowRatio { get; set; }
    public decimal? DebtServiceCoverageRatio { get; set; }
    public decimal? InterestCoverageRatio { get; set; }
    public decimal? ShortTermOperatingCashFlowCoverageRatio { get; set; }
    public decimal? OperatingCashFlowCoverageRatio { get; set; }
    public decimal? CapitalExpenditureCoverageRatio { get; set; }

    // Dividend
    public decimal? DividendPaidAndCapexCoverageRatio { get; set; }
    public decimal? DividendPayoutRatio { get; set; }
    public decimal? DividendYield { get; set; }
    public decimal? DividendYieldPercentage { get; set; }

    // Per-share metrics
    public decimal? RevenuePerShare { get; set; }
    public decimal? NetIncomePerShare { get; set; }
    public decimal? InterestDebtPerShare { get; set; }
    public decimal? CashPerShare { get; set; }
    public decimal? BookValuePerShare { get; set; }
    public decimal? TangibleBookValuePerShare { get; set; }
    public decimal? ShareholdersEquityPerShare { get; set; }
    public decimal? OperatingCashFlowPerShare { get; set; }
    public decimal? CapexPerShare { get; set; }
    public decimal? FreeCashFlowPerShare { get; set; }

    // Other
    public decimal? NetIncomePerEbt { get; set; }
    public decimal? EbtPerEbit { get; set; }
    public decimal? PriceToFairValue { get; set; }
    public decimal? DebtToMarketCap { get; set; }
    public decimal? EffectiveTaxRate { get; set; }
    public decimal? EnterpriseValueMultiple { get; set; }
}
