using MarketPal.Application.Alerts;
using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Common.Settings;
using MarketPal.Domain.Auth;
using MarketPal.Domain.Billing;
using Microsoft.Extensions.Options;

namespace MarketPal.Application.Common;

/// <summary>
/// Reconciles a user's Patreon flag with their Stripe subscription discount AND their
/// entitlement / token state. Called from the Discord login handler today, and (planned)
/// from a scheduled bot-driven role check job. Only mutates the in-memory <see cref="User"/>;
/// the caller is responsible for SaveChangesAsync.
/// </summary>
public class PatreonEntitlementSyncer(
    IStripeService stripeService,
    ISubscriptionRepository subscriptionRepository,
    IAlertLimitService alertLimitService,
    IOptions<StripeOptions> stripeOptions)
{
    private readonly StripeOptions _stripeOptions = stripeOptions.Value;

    public async Task SyncAsync(User user, bool nowPatreonMember, CancellationToken ct = default)
    {
        var changed = user.PatreonMember != nowPatreonMember;
        user.PatreonMember = nowPatreonMember;

        if (!changed) return;

        var sub = await subscriptionRepository.GetByUserIdAsync(user.Id, ct);
        var hasActiveStripe = sub is
        {
            Status: SubscriptionStatus.Active or SubscriptionStatus.Canceling or SubscriptionStatus.PastDue
        };

        // Coupon sync — only applies to active/paying subscriptions.
        if (sub is { Status: SubscriptionStatus.Active or SubscriptionStatus.Canceling })
        {
            if (nowPatreonMember)
                await stripeService.AttachPatreonCouponAsync(sub.StripeSubscriptionId, ct);
            else
                await stripeService.RemovePatreonCouponAsync(sub.StripeSubscriptionId, ct);
        }

        // Entitlement transitions — when Stripe is active, it dominates and we leave
        // EntitlementSource = Stripe untouched. Only adjust when there's no active sub.
        if (hasActiveStripe) return;

        if (nowPatreonMember)
            EntitlementGrants.GrantPatreon(user, _stripeOptions);
        else
            EntitlementGrants.RevokeAll(user);

        // Effective plan is now Patreon-Tier1 or no-sub — reconcile the enabled-alert limit (this writes
        // to the alerts table directly, unlike the User mutations above which the caller persists).
        var plan = nowPatreonMember ? SubscriptionPlan.Tier1 : (SubscriptionPlan?)null;
        await alertLimitService.ReconcileEnabledAsync(user.Id, plan, ct);
    }
}
