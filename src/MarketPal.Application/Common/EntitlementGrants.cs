using MarketPal.Application.Common.Settings;
using MarketPal.Domain.Auth;
using MarketPal.Domain.Billing;

namespace MarketPal.Application.Common;

/// <summary>
/// State-transition helpers for a user's entitlement and token balance. Centralizes the
/// four canonical writes so every call site (Discord login, Patreon syncer, Stripe webhook,
/// daily renewal job) ends up with the same shape of mutation.
///
/// Rule (mirrors <see cref="EffectivePlanResolver"/>):
///   EntitlementSource = Stripe → TokenBalance = tier.Tokens, NextTokenGrantAt = period or +1mo
///   EntitlementSource = Patreon → TokenBalance = Tier1.Tokens, NextTokenGrantAt = now + 1mo
///   EntitlementSource = None → TokenBalance = 0, NextTokenGrantAt = null
/// </summary>
public static class EntitlementGrants
{
    /// <summary>Grant Patreon tokens (Tier1 amount), schedule next grant in one month.</summary>
    public static void GrantPatreon(User user, StripeOptions stripeOptions)
    {
        var now = DateTime.UtcNow;
        user.EntitlementSource = EntitlementSource.Patreon;
        user.TokenBalance = stripeOptions.Tiers[SubscriptionPlan.Tier1].Tokens;
        user.LastTokenGrantAt = now;
        user.NextTokenGrantAt = now.AddMonths(1);
        user.UpdatedAt = now;
    }

    /// <summary>Grant Stripe tokens for the given plan. Used by webhook + renewal job.</summary>
    /// <param name="nextGrantAt">Period end (from Stripe) or computed now+1mo (from the job).</param>
    public static void GrantStripe(User user, SubscriptionPlan plan, StripeOptions stripeOptions, DateTime? nextGrantAt)
    {
        var now = DateTime.UtcNow;
        user.EntitlementSource = EntitlementSource.Stripe;
        user.TokenBalance = stripeOptions.Tiers[plan].Tokens;
        user.LastTokenGrantAt = now;
        user.NextTokenGrantAt = nextGrantAt;
        user.UpdatedAt = now;
    }

    /// <summary>Revoke all entitlement: tokens to zero, no future grant scheduled.</summary>
    public static void RevokeAll(User user)
    {
        user.EntitlementSource = EntitlementSource.None;
        user.TokenBalance = 0;
        user.NextTokenGrantAt = null;
        user.UpdatedAt = DateTime.UtcNow;
        // LastTokenGrantAt intentionally preserved for audit / "previously was X" diagnostics.
    }
}
