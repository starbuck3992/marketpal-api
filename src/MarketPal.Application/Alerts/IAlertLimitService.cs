using MarketPal.Domain.Billing;

namespace MarketPal.Application.Alerts;

/// <summary>
/// The single home for the tiered alert limits: how many alerts a user may have ENABLED at once
/// (by effective subscription plan) and the flat total-alert ceiling. Used at create + enable to gate,
/// and at every plan-change site to reconcile (disable excess) on a downgrade.
/// </summary>
public interface IAlertLimitService
{
    /// <summary>Flat ceiling on total alerts (enabled + disabled) per user.</summary>
    int TotalAlertCap { get; }

    /// <summary>Max ENABLED alerts for the given effective plan (null = no subscription).</summary>
    int LimitFor(SubscriptionPlan? plan);

    /// <summary>
    /// True if the user can enable one more alert — i.e. their current enabled count is below their
    /// plan's limit. Resolves the effective plan (subscription or Patreon) internally.
    /// </summary>
    Task<bool> CanEnableMoreAsync(Guid userId, CancellationToken ct = default);

    /// <summary>
    /// Enforces the plan's enabled-limit by disabling the user's excess enabled alerts, keeping the
    /// newest N (by CreatedAt). Idempotent — a no-op when the user is already within their limit, so it
    /// is safe to call on every plan transition (upgrades included). Plan is passed in so callers at a
    /// subscription-change site don't depend on read ordering.
    /// </summary>
    Task ReconcileEnabledAsync(Guid userId, SubscriptionPlan? plan, CancellationToken ct = default);
}
