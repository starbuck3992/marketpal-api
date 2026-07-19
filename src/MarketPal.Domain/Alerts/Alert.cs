using MarketPal.Domain.Auth;
using MarketPal.Domain.Common;
using MarketPal.Domain.Market;

namespace MarketPal.Domain.Alerts;

/// <summary>
/// A user-defined alert on a stock. One row is exactly one of two kinds (<see cref="Type"/>):
/// a metric-threshold alert (the Metric* + Frequency fields) or a report-event alert
/// (the <see cref="EventType"/> field). The unused kind's fields are null.
/// Card 1 defines/stores/manages alerts only — evaluation and delivery come later.
/// </summary>
public class Alert : BaseEntity
{
    public Guid UserId { get; set; }
    public Guid StockId { get; set; }
    public AlertType Type { get; set; }

    public required string Name { get; set; }
    public bool IsEnabled { get; set; } = true;

    // Comma-separated DeliveryChannel names, e.g. "Email,Discord". Stored preference only (Card 3 delivers).
    public required string DeliveryChannels { get; set; }

    // Metric-threshold fields — set when Type == MetricThreshold, null otherwise.
    public string? MetricName { get; set; }         // a period financial-DTO property name, e.g. "Revenue"
    public AlertOperator? Operator { get; set; }
    public decimal? ThresholdValue { get; set; }
    public AlertFrequency? Frequency { get; set; }

    // Report-event field — set when Type == ReportEvent, null otherwise.
    public ReportEventType? EventType { get; set; }

    // Report-event AI-summary preference (earnings + insider): when on, the delivered notification
    // includes the AI summary; when off, raw numbers/info only. Default on. Ignored for metric alerts.
    public bool GenerateAiSummary { get; set; } = true;

    // Navigation
    public User User { get; set; } = null!;
    public Stock Stock { get; set; } = null!;
}
