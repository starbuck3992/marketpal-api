using MarketPal.Domain.Common;

namespace MarketPal.Domain.Alerts;

/// <summary>
/// Per-alert transition memory that drives rising-edge firing for metric alerts. Kept in its OWN table
/// (not on alerts.alerts) so this high-churn write path never touches the alert's unique CRUD indexes.
/// One row per alert, created lazily on first evaluation.
/// </summary>
public class AlertEvalState : BaseEntity
{
    public Guid AlertId { get; set; }

    public bool? LastConditionMet { get; set; }     // was the condition true at the previous evaluation? (null = never)
    public decimal? LastEvaluatedValue { get; set; } // last metric value observed (diagnostics / future use)
    public DateTime? LastFiredAt { get; set; }       // cooldown anchor (enforcement deferred)

    // Navigation
    public Alert Alert { get; set; } = null!;
}
