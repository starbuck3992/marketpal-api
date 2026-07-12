namespace MarketPal.Domain.Financials;

/// <summary>
/// Marker for the period-based financial tables (income statement, balance sheet, cash flow,
/// key metrics, ratios) — all keyed by (StockId, FiscalYear, Period). Lets the alert evaluator
/// read the latest period generically across the five sources.
/// </summary>
public interface IPeriodStatement
{
    Guid StockId { get; }
    int FiscalYear { get; }
    string Period { get; }
}
