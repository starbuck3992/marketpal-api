using MarketPal.Domain.Alerts;

namespace MarketPal.Application.Common.Interfaces;

public interface IAlertFireRepository : IRepository<AlertFire>
{
    /// <summary>
    /// Inserts Pending fires, skipping any that already exist (UNIQUE (AlertId, EventKey)) via
    /// INSERT … ON CONFLICT DO NOTHING. Returns the number newly inserted. Idempotent — a replay of the
    /// same evaluation window collapses to the existing rows, so an alert never fires twice per event.
    /// </summary>
    Task<int> InsertPendingIgnoreDuplicatesAsync(IReadOnlyList<AlertFire> fires, CancellationToken ct = default);

    /// <summary>
    /// Pending fires whose retry time has arrived (NextAttemptAt null or ≤ now), oldest first,
    /// with Alert→Stock loaded for message composition. Read-only (no tracking) — delivery state
    /// is written back via <see cref="ApplyDeliveryStateAsync"/>.
    /// </summary>
    Task<List<AlertFire>> GetDuePendingAsync(int take, DateTime now, CancellationToken ct = default);

    /// <summary>
    /// Atomically claims a due Pending fire for this delivery execution by leasing it (bumps
    /// NextAttemptAt to <paramref name="leaseUntil"/>), conditional on it still being Pending, unclaimed
    /// (due at <paramref name="now"/>), and at the <paramref name="expectedAttemptCount"/> the caller
    /// loaded. Returns false if another overlapping execution already owns it — the caller must then skip
    /// the fire, so no fire is sent twice. A crashed run's lease expires and the fire becomes due again.
    /// </summary>
    Task<bool> TryClaimForDeliveryAsync(
        Guid fireId, int expectedAttemptCount, DateTime now, DateTime leaseUntil, CancellationToken ct = default);

    /// <summary>
    /// Persists one fire's delivery outcome (single UPDATE, bypasses tracking) — durable per fire,
    /// so a crash mid-batch never loses completed work. Guarded on Status == Pending so a stale
    /// execution can never overwrite a terminal Sent/Failed state.
    /// </summary>
    Task ApplyDeliveryStateAsync(
        Guid fireId, AlertFireStatus status, int attemptCount, DateTime? nextAttemptAt, string? lastError,
        CancellationToken ct = default);

    /// <summary>A user's fires (their notification history), newest first, Alert→Stock loaded.</summary>
    Task<(List<AlertFire> Items, int TotalCount)> GetByUserIdPagedAsync(
        Guid userId, int skip, int take, CancellationToken ct = default);
}
