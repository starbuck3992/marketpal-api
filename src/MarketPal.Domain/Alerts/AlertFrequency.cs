namespace MarketPal.Domain.Alerts;

/// <summary>
/// Which reporting period a metric-threshold alert evaluates against.
/// Annual = latest FY report; Quarterly = latest quarterly report.
/// Stored as a string in the DB (see AlertConfiguration).
/// </summary>
public enum AlertFrequency
{
    Annual,
    Quarterly
}
