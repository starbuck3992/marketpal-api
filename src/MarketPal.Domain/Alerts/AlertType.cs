namespace MarketPal.Domain.Alerts;

/// <summary>
/// Which kind of alert this row is. Stored as a string (see AlertConfiguration) so the
/// discriminator stays readable and reordering the enum can't corrupt existing rows.
/// </summary>
public enum AlertType
{
    MetricThreshold,    // a fundamental metric crossing a threshold (MetricName/Operator/ThresholdValue/Frequency)
    ReportEvent         // a new report/event for the stock (EventType)
}
