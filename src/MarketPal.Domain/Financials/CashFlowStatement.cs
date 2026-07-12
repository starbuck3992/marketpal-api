using MarketPal.Domain.Common;
using MarketPal.Domain.Market;

namespace MarketPal.Domain.Financials;

public class CashFlowStatement : BaseEntity, IPeriodStatement
{
    // ── Reporting metadata ───────────────────────────────────────────────
    public Guid StockId { get; set; }
    public required DateOnly Date { get; set; }
    public required string Period { get; set; }          // Q1, Q2, Q3, Q4, FY
    public int FiscalYear { get; set; }
    public required string ReportedCurrency { get; set; }
    public DateOnly FilingDate { get; set; }
    public DateTime AcceptedDate { get; set; }
    public string? Cik { get; set; }

    // ── Operating activities ─────────────────────────────────────────────
    public decimal NetIncome { get; set; }
    public decimal DepreciationAndAmortization { get; set; }
    public decimal DeferredIncomeTax { get; set; }
    public decimal StockBasedCompensation { get; set; }
    public decimal ChangeInWorkingCapital { get; set; }
    public decimal AccountsReceivables { get; set; }
    public decimal Inventory { get; set; }
    public decimal AccountsPayables { get; set; }
    public decimal OtherWorkingCapital { get; set; }
    public decimal OtherNonCashItems { get; set; }
    public decimal NetCashProvidedByOperatingActivities { get; set; }

    // ── Investing activities ─────────────────────────────────────────────
    public decimal InvestmentsInPropertyPlantAndEquipment { get; set; }
    public decimal AcquisitionsNet { get; set; }
    public decimal PurchasesOfInvestments { get; set; }
    public decimal SalesMaturitiesOfInvestments { get; set; }
    public decimal OtherInvestingActivities { get; set; }
    public decimal NetCashProvidedByInvestingActivities { get; set; }

    // ── Financing activities ─────────────────────────────────────────────
    public decimal NetDebtIssuance { get; set; }
    public decimal LongTermNetDebtIssuance { get; set; }
    public decimal ShortTermNetDebtIssuance { get; set; }
    public decimal NetStockIssuance { get; set; }
    public decimal NetCommonStockIssuance { get; set; }
    public decimal CommonStockIssuance { get; set; }
    public decimal CommonStockRepurchased { get; set; }
    public decimal NetPreferredStockIssuance { get; set; }
    public decimal NetDividendsPaid { get; set; }
    public decimal CommonDividendsPaid { get; set; }
    public decimal PreferredDividendsPaid { get; set; }
    public decimal OtherFinancingActivities { get; set; }
    public decimal NetCashProvidedByFinancingActivities { get; set; }

    // ── Cash summary ─────────────────────────────────────────────────────
    public decimal EffectOfForexChangesOnCash { get; set; }
    public decimal NetChangeInCash { get; set; }
    public decimal CashAtEndOfPeriod { get; set; }
    public decimal CashAtBeginningOfPeriod { get; set; }
    public decimal OperatingCashFlow { get; set; }
    public decimal CapitalExpenditure { get; set; }
    public decimal FreeCashFlow { get; set; }
    public decimal IncomeTaxesPaid { get; set; }
    public decimal InterestPaid { get; set; }

    // SHA-256 hex of the FMP-sourced field values; null until backfilled.
    public string? Hash { get; set; }

    // ── Navigation ───────────────────────────────────────────────────────
    public Stock Stock { get; set; } = null!;
}
