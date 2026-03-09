using MarketPal.Domain.Common;
using MarketPal.Domain.Market;

namespace MarketPal.Domain.Financials;

public class KeyMetricsTtm : BaseEntity
{
    public Guid StockId { get; set; }
    public Stock Stock { get; set; } = null!;
    
    public DateTime LastImportedAt { get; set; }

    // Per-share metrics
    public decimal? RevenuePerShare { get; set; }
    public decimal? NetIncomePerShare { get; set; }
    public decimal? OperatingCashFlowPerShare { get; set; }
    public decimal? FreeCashFlowPerShare { get; set; }
    public decimal? CashPerShare { get; set; }
    public decimal? BookValuePerShare { get; set; }
    public decimal? TangibleBookValuePerShare { get; set; }
    public decimal? ShareholdersEquityPerShare { get; set; }
    public decimal? InterestDebtPerShare { get; set; }
    public decimal? CapexPerShare { get; set; }

    // Valuation ratios
    public decimal? PeRatio { get; set; }
    public decimal? PriceToSalesRatio { get; set; }
    public decimal? PbRatio { get; set; }
    public decimal? PtbRatio { get; set; }
    public decimal? EvToSales { get; set; }
    public decimal? EnterpriseValueOverEbitda { get; set; }
    public decimal? EvToOperatingCashFlow { get; set; }
    public decimal? EvToFreeCashFlow { get; set; }
    public decimal? PocfRatio { get; set; }
    public decimal? PfcfRatio { get; set; }

    // Yield & payout
    public decimal? EarningsYield { get; set; }
    public decimal? FreeCashFlowYield { get; set; }
    public decimal? DividendYield { get; set; }
    public decimal? PayoutRatio { get; set; }

    // Profitability & quality
    public decimal? Roic { get; set; }
    public decimal? ReturnOnTangibleAssets { get; set; }
    public decimal? Roe { get; set; }
    public decimal? IncomeQuality { get; set; }

    // Leverage & liquidity
    public decimal? DebtToEquity { get; set; }
    public decimal? DebtToAssets { get; set; }
    public decimal? NetDebtToEbitda { get; set; }
    public decimal? CurrentRatio { get; set; }
    public decimal? InterestCoverage { get; set; }

    // Efficiency / turnover
    public decimal? DaysSalesOutstanding { get; set; }
    public decimal? DaysPayablesOutstanding { get; set; }
    public decimal? DaysOfInventoryOnHand { get; set; }
    public decimal? ReceivablesTurnover { get; set; }
    public decimal? PayablesTurnover { get; set; }
    public decimal? InventoryTurnover { get; set; }

    // Absolute value metrics
    public decimal? MarketCap { get; set; }
    public decimal? EnterpriseValue { get; set; }
    public decimal? WorkingCapital { get; set; }
    public decimal? TangibleAssetValue { get; set; }
    public decimal? NetCurrentAssetValue { get; set; }
    public decimal? GrahamNumber { get; set; }
    public decimal? GrahamNetNet { get; set; }
}