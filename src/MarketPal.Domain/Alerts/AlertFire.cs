using MarketPal.Domain.Common;

namespace MarketPal.Domain.Alerts;

/// <summary>
/// A recorded firing of an alert — the Pending queue Card 3 (delivery) drains. Exactly-once per
/// triggering event via the UNIQUE (AlertId, EventKey): <see cref="EventKey"/> is content-addressed
/// (derived only from the event, never wall-clock), so a re-run of the evaluator collapses to one row.
/// Snapshot fields (UserId, ThresholdValueAtFire, DeliveryChannelsSnapshot, ...) are copied at fire time
/// so Card 3's message stays correct even if the alert is later edited or deleted.
/// </summary>
public class AlertFire : BaseEntity
{
    public Guid AlertId { get; set; }
    public Guid UserId { get; set; }                    // denormalized snapshot for Card 3 fan-out

    public required string EventKey { get; set; }       // dedup identity of the triggering event
    public AlertFireStatus Status { get; set; } = AlertFireStatus.Pending;

    public decimal? ObservedValue { get; set; }         // metric value that crossed (null for report events)
    public decimal? ThresholdValueAtFire { get; set; }  // snapshot of the alert's threshold at fire time
    public string? FiredForPeriod { get; set; }         // e.g. "FY-2024" / "Q3-2024" / earnings date; null for insider
    public required string DeliveryChannelsSnapshot { get; set; } // CSV copied from the alert at fire time

    public DateTime TriggeredAt { get; set; }

    // Delivery retry state (Card 3): a transiently-failed send stays Pending and is retried with
    // backoff until MaxAttempts, then Failed. LastError holds the outcome reason (never PII).
    public int AttemptCount { get; set; }
    public DateTime? NextAttemptAt { get; set; }
    public string? LastError { get; set; }

    // Navigation
    public Alert Alert { get; set; } = null!;
}
