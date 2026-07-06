using MarketPal.Domain.Common;
using MarketPal.Domain.Market;

namespace MarketPal.Domain.Financials;

public class BalanceSheet : BaseEntity, IPeriodStatement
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

    // ── Current assets ───────────────────────────────────────────────────
    public decimal CashAndCashEquivalents { get; set; }
    public decimal ShortTermInvestments { get; set; }
    public decimal CashAndShortTermInvestments { get; set; }
    public decimal NetReceivables { get; set; }
    public decimal AccountsReceivables { get; set; }
    public decimal OtherReceivables { get; set; }
    public decimal Inventory { get; set; }
    public decimal Prepaids { get; set; }
    public decimal OtherCurrentAssets { get; set; }
    public decimal TotalCurrentAssets { get; set; }

    // ── Non-current assets ───────────────────────────────────────────────
    public decimal PropertyPlantEquipmentNet { get; set; }
    public decimal Goodwill { get; set; }
    public decimal IntangibleAssets { get; set; }
    public decimal GoodwillAndIntangibleAssets { get; set; }
    public decimal LongTermInvestments { get; set; }
    public decimal TaxAssets { get; set; }
    public decimal OtherNonCurrentAssets { get; set; }
    public decimal TotalNonCurrentAssets { get; set; }

    // ── Total assets ─────────────────────────────────────────────────────
    public decimal OtherAssets { get; set; }
    public decimal TotalAssets { get; set; }

    // ── Current liabilities ──────────────────────────────────────────────
    public decimal TotalPayables { get; set; }
    public decimal AccountPayables { get; set; }
    public decimal OtherPayables { get; set; }
    public decimal AccruedExpenses { get; set; }
    public decimal ShortTermDebt { get; set; }
    public decimal CapitalLeaseObligationsCurrent { get; set; }
    public decimal TaxPayables { get; set; }
    public decimal DeferredRevenue { get; set; }
    public decimal OtherCurrentLiabilities { get; set; }
    public decimal TotalCurrentLiabilities { get; set; }

    // ── Non-current liabilities ──────────────────────────────────────────
    public decimal LongTermDebt { get; set; }
    public decimal CapitalLeaseObligationsNonCurrent { get; set; }
    public decimal DeferredRevenueNonCurrent { get; set; }
    public decimal DeferredTaxLiabilitiesNonCurrent { get; set; }
    public decimal OtherNonCurrentLiabilities { get; set; }
    public decimal TotalNonCurrentLiabilities { get; set; }

    // ── Total liabilities ────────────────────────────────────────────────
    public decimal OtherLiabilities { get; set; }
    public decimal CapitalLeaseObligations { get; set; }
    public decimal TotalLiabilities { get; set; }

    // ── Stockholders' equity ─────────────────────────────────────────────
    public decimal TreasuryStock { get; set; }
    public decimal PreferredStock { get; set; }
    public decimal CommonStock { get; set; }
    public decimal RetainedEarnings { get; set; }
    public decimal AdditionalPaidInCapital { get; set; }
    public decimal AccumulatedOtherComprehensiveIncomeLoss { get; set; }
    public decimal OtherTotalStockholdersEquity { get; set; }
    public decimal TotalStockholdersEquity { get; set; }
    public decimal TotalEquity { get; set; }
    public decimal MinorityInterest { get; set; }
    public decimal TotalLiabilitiesAndTotalEquity { get; set; }

    // ── Derived totals ───────────────────────────────────────────────────
    public decimal TotalInvestments { get; set; }
    public decimal TotalDebt { get; set; }
    public decimal NetDebt { get; set; }

    // SHA-256 hex of the FMP-sourced field values; null until backfilled.
    public string? Hash { get; set; }

    // ── Navigation ───────────────────────────────────────────────────────
    public Stock Stock { get; set; } = null!;
}
