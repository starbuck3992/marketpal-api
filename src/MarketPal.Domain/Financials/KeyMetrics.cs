using MarketPal.Domain.Common;
using MarketPal.Domain.Market;

namespace MarketPal.Domain.Financials;

public class KeyMetrics : BaseEntity, IPeriodStatement
{
    public Guid StockId { get; set; }
    public Stock Stock { get; set; } = null!;

    public required DateTime Date { get; set; }
    public required int FiscalYear { get; set; }
    public required string Period { get; set; }
    public required string ReportedCurrency { get; set; }

    // Enterprise value & multiples
    public decimal? MarketCap { get; set; }
    public decimal? EnterpriseValue { get; set; }
    public decimal? EvToSales { get; set; }
    public decimal? EvToOperatingCashFlow { get; set; }
    public decimal? EvToFreeCashFlow { get; set; }
    public decimal? EvToEbitda { get; set; }
    public decimal? NetDebtToEbitda { get; set; }

    // Liquidity
    public decimal? CurrentRatio { get; set; }

    // Quality
    public decimal? IncomeQuality { get; set; }

    // Graham
    public decimal? GrahamNumber { get; set; }
    public decimal? GrahamNetNet { get; set; }

    // Tax & interest burden
    public decimal? TaxBurden { get; set; }
    public decimal? InterestBurden { get; set; }

    // Capital
    public decimal? WorkingCapital { get; set; }
    public decimal? InvestedCapital { get; set; }

    // Returns
    public decimal? ReturnOnAssets { get; set; }
    public decimal? OperatingReturnOnAssets { get; set; }
    public decimal? ReturnOnTangibleAssets { get; set; }
    public decimal? ReturnOnEquity { get; set; }
    public decimal? ReturnOnInvestedCapital { get; set; }
    public decimal? ReturnOnCapitalEmployed { get; set; }

    // Yields
    public decimal? EarningsYield { get; set; }
    public decimal? FreeCashFlowYield { get; set; }

    // Capex ratios
    public decimal? CapexToOperatingCashFlow { get; set; }
    public decimal? CapexToDepreciation { get; set; }
    public decimal? CapexToRevenue { get; set; }

    // Revenue ratios
    public decimal? SgaToRevenue { get; set; }
    public decimal? RndToRevenue { get; set; }
    public decimal? StockBasedCompensationToRevenue { get; set; }
    public decimal? IntangiblesToTotalAssets { get; set; }

    // Averages
    public decimal? AverageReceivables { get; set; }
    public decimal? AveragePayables { get; set; }
    public decimal? AverageInventory { get; set; }

    // Efficiency / turnover
    public decimal? DaysOfSalesOutstanding { get; set; }
    public decimal? DaysOfPayablesOutstanding { get; set; }
    public decimal? DaysOfInventoryOutstanding { get; set; }
    public decimal? OperatingCycle { get; set; }
    public decimal? CashConversionCycle { get; set; }

    // Cash flow
    public decimal? FreeCashFlowToEquity { get; set; }
    public decimal? FreeCashFlowToFirm { get; set; }

    // Asset values
    public decimal? TangibleAssetValue { get; set; }
    public decimal? NetCurrentAssetValue { get; set; }
}
