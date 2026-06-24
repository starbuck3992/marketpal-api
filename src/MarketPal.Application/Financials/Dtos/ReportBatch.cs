namespace MarketPal.Application.Financials.Dtos;

/// <summary>
/// One requested report cell in a batch: a stock's report for a specific fiscal (year, period). Matches
/// the (ticker, fiscalYear, period) the dashboard earnings list resolves per row.
/// </summary>
public record ReportPeriodRequest(string Ticker, int FiscalYear, string Period);

/// <summary>
/// A batch report result cell — the requested key echoed back (for correlation, since callers may send
/// many cells with different periods) plus the data, which is null when there's no report for that
/// stock/period (unknown ticker, invalid period, or not yet filed/imported).
/// </summary>
public record ReportItem<T>(string Ticker, int FiscalYear, string Period, T? Data) where T : class;
