namespace MarketPal.Application.Alerts;

/// <summary>
/// The evaluation watermark dataTypes (alerts.alert_watermarks.DataType). One cursor per (stock, dataType).
/// Distinct from ImportDataTypes (which track import freshness).
/// </summary>
public static class AlertDataTypes
{
    public const string Metric = "Metric";     // period fundamentals (income/balance/cashflow/keymetrics/ratios)
    public const string Earnings = "Earnings"; // earnings-actuals reported
    public const string Insider = "Insider";   // new insider Form 4/5 filings
}
