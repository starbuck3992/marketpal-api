using MarketPal.Domain.Alerts;

namespace MarketPal.Application.Common.Interfaces;

public interface IAlertRepository : IRepository<Alert>
{
    /// <summary>All of a user's alerts, newest-created last, with the Stock included (for the ticker).</summary>
    Task<List<Alert>> GetByUserIdAsync(Guid userId, CancellationToken ct = default);

    /// <summary>
    /// A single alert scoped to its owner (Stock included). Pass <paramref name="track"/> = true to load
    /// it tracked for a subsequent update; false for a read-only path. Null if not the user's.
    /// </summary>
    Task<Alert?> GetByIdForUserAsync(Guid alertId, Guid userId, bool track, CancellationToken ct = default);

    /// <summary>
    /// Inserts the alert, letting the DB's unique indexes enforce name/rule uniqueness under concurrency.
    /// Returns false when a concurrent create won the race and the unique index rejected this row
    /// (nothing written); true on success. The handler's pre-checks are the fast path; this is the backstop.
    /// </summary>
    Task<bool> TryInsertAsync(Alert alert, CancellationToken ct = default);

    Task<int> CountByUserIdAsync(Guid userId, CancellationToken ct = default);

    /// <summary>Count of the user's ENABLED alerts — for the tiered enabled-alert limit check.</summary>
    Task<int> CountEnabledByUserIdAsync(Guid userId, CancellationToken ct = default);

    /// <summary>
    /// Disables all but the newest <paramref name="keep"/> ENABLED alerts of the user (by CreatedAt desc);
    /// <paramref name="keep"/> ≤ 0 disables every enabled alert. Enforces the tier limit on downgrade.
    /// Returns rows disabled (0 when the user is already within the limit).
    /// </summary>
    Task<int> DisableEnabledExceptNewestAsync(Guid userId, int keep, CancellationToken ct = default);

    Task<bool> ExistsByNameAsync(Guid userId, string name, Guid? excludeAlertId = null, CancellationToken ct = default);

    Task<bool> MetricAlertExistsAsync(
        Guid userId, Guid stockId, string metricName, AlertOperator op, decimal threshold, AlertFrequency frequency,
        CancellationToken ct = default);

    Task<bool> ReportAlertExistsAsync(Guid userId, Guid stockId, ReportEventType eventType, CancellationToken ct = default);

    /// <summary>Deletes the alert only if it belongs to the user. Returns rows deleted (0 = not found/not owner).</summary>
    Task<int> DeleteForUserAsync(Guid alertId, Guid userId, CancellationToken ct = default);

    /// <summary>
    /// Disables every enabled alert owned by the user (bulk <c>IsEnabled = false</c>). Called when an
    /// account is deleted/anonymized so the evaluation engine stops generating fires for it. Returns
    /// rows updated.
    /// </summary>
    Task<int> DisableAllForUserAsync(Guid userId, CancellationToken ct = default);

    // ── Evaluation engine (Card 2) ────────────────────────────────────────

    /// <summary>Distinct stock ids that have at least one enabled alert of the given kind.</summary>
    Task<List<Guid>> GetStockIdsWithEnabledAlertsAsync(AlertType type, CancellationToken ct = default);

    /// <summary>Distinct stock ids that have at least one enabled report-event alert of the given event type.</summary>
    Task<List<Guid>> GetStockIdsWithEnabledReportAlertsAsync(ReportEventType eventType, CancellationToken ct = default);

    /// <summary>Enabled alerts of the given kind on a single stock.</summary>
    Task<List<Alert>> GetEnabledByStockAndTypeAsync(Guid stockId, AlertType type, CancellationToken ct = default);

    /// <summary>
    /// Distinct stock ids with an enabled metric-threshold alert whose metric is in the given set —
    /// used to scope the daily KeyMetrics/Ratios reimport job.
    /// </summary>
    Task<List<Guid>> GetStockIdsWithEnabledMetricInAsync(IReadOnlyCollection<string> metricNames, CancellationToken ct = default);
}
