using MarketPal.Domain.Common;
using MarketPal.Domain.Market;

namespace MarketPal.Domain.Financials;

public class IncomeStatement : BaseEntity, IPeriodStatement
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

    // ── Revenue & costs ──────────────────────────────────────────────────
    public decimal Revenue { get; set; }
    public decimal CostOfRevenue { get; set; }
    public decimal GrossProfit { get; set; }

    // ── Operating expenses ───────────────────────────────────────────────
    public decimal ResearchAndDevelopmentExpenses { get; set; }
    public decimal GeneralAndAdministrativeExpenses { get; set; }
    public decimal SellingAndMarketingExpenses { get; set; }
    public decimal SellingGeneralAndAdministrativeExpenses { get; set; }
    public decimal OtherExpenses { get; set; }
    public decimal OperatingExpenses { get; set; }
    public decimal CostAndExpenses { get; set; }

    // ── Interest ─────────────────────────────────────────────────────────
    public decimal NetInterestIncome { get; set; }
    public decimal InterestIncome { get; set; }
    public decimal InterestExpense { get; set; }

    // ── Earnings metrics ─────────────────────────────────────────────────
    public decimal DepreciationAndAmortization { get; set; }
    public decimal Ebitda { get; set; }
    public decimal Ebit { get; set; }

    // ── Operating & non-operating income ─────────────────────────────────
    public decimal NonOperatingIncomeExcludingInterest { get; set; }
    public decimal OperatingIncome { get; set; }
    public decimal TotalOtherIncomeExpensesNet { get; set; }

    // ── Tax & net income ─────────────────────────────────────────────────
    public decimal IncomeBeforeTax { get; set; }
    public decimal IncomeTaxExpense { get; set; }
    public decimal NetIncomeFromContinuingOperations { get; set; }
    public decimal NetIncomeFromDiscontinuedOperations { get; set; }
    public decimal OtherAdjustmentsToNetIncome { get; set; }
    public decimal NetIncome { get; set; }
    public decimal NetIncomeDeductions { get; set; }
    public decimal BottomLineNetIncome { get; set; }

    // ── Per-share data ───────────────────────────────────────────────────
    public decimal Eps { get; set; }
    public decimal EpsDiluted { get; set; }
    public decimal WeightedAverageShsOut { get; set; }
    public decimal WeightedAverageShsOutDil { get; set; }

    // SHA-256 hex of the FMP-sourced field values; null until backfilled.
    public string? Hash { get; set; }

    // ── Navigation ───────────────────────────────────────────────────────
    public Stock Stock { get; set; } = null!;
}
