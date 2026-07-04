namespace MarketPal.Domain.Alerts;

/// <summary>
/// Which report/event a report-event alert fires on.
/// <see cref="Insider"/> covers any new insider Form 4/5 filing for the stock.
/// (13F filings are reserved as "coming soon" and are not selectable yet.)
/// Stored as a string in the DB (see AlertConfiguration).
/// </summary>
public enum ReportEventType
{
    Earnings,   // fires when the stock's earnings actuals are reported (not at the announced date)
    Insider     // fires on any new insider Form 4/5 filing for the stock
}
