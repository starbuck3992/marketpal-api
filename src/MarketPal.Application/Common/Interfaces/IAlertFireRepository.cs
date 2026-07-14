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
    /// Persists one fire's delivery outcome (single UPDATE, bypasses tracking) — durable per fire,
    /// so a crash mid-batch never loses completed work.
    /// </summary>
    Task ApplyDeliveryStateAsync(
        Guid fireId, AlertFireStatus status, int attemptCount, DateTime? nextAttemptAt, string? lastError,
        CancellationToken ct = default);

    /// <summary>A user's fires (their notification history), newest first, Alert→Stock loaded.</summary>
    Task<(List<AlertFire> Items, int TotalCount)> GetByUserIdPagedAsync(
        Guid userId, int skip, int take, CancellationToken ct = default);
}
