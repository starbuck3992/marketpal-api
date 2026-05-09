using MarketPal.Application.Common.Interfaces;
using MarketPal.Domain.Auth;
using MarketPal.Domain.Billing;

namespace MarketPal.Application.Common;

/// <summary>
/// Reconciles a user's Patreon flag with their Stripe subscription discount.
/// Called from the Discord login handler today, and (planned) from a scheduled
/// bot-driven role check job. Only mutates the in-memory <see cref="User"/>; the
/// caller is responsible for SaveChangesAsync.
/// </summary>
public class PatreonEntitlementSyncer(
    IStripeService stripeService,
    ISubscriptionRepository subscriptionRepository)
{
    public async Task SyncAsync(User user, bool nowPatreonMember, CancellationToken ct = default)
    {
        var changed = user.PatreonMember != nowPatreonMember;
        user.PatreonMember = nowPatreonMember;

        if (!changed) return;

        var sub = await subscriptionRepository.GetByUserIdAsync(user.Id, ct);
        if (sub is null) return;

        // Only paid/paying subs can carry discounts. Skip Canceled/Incomplete/Unpaid/PastDue.
        if (sub.Status is not SubscriptionStatus.Active and not SubscriptionStatus.Canceling)
            return;

        if (nowPatreonMember)
            await stripeService.AttachPatreonCouponAsync(sub.StripeSubscriptionId, ct);
        else
            await stripeService.RemovePatreonCouponAsync(sub.StripeSubscriptionId, ct);
    }
}
