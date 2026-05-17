using MarketPal.Domain.Auth;
using MarketPal.Domain.Billing;

namespace MarketPal.Application.Common;

public static class EffectivePlanResolver
{
    public static SubscriptionPlan? Resolve(User user, Subscription? subscription)
    {
        // PastDue keeps access during Stripe's payment-retry grace window.
        if (subscription is not null && IsEntitled(subscription.Status))
            return subscription.Plan;

        // Patreon members get Tier1 for free as long as they hold the Discord role.
        if (user.PatreonMember)
            return SubscriptionPlan.Tier1;

        return null;
    }

    private static bool IsEntitled(SubscriptionStatus status) =>
        status is SubscriptionStatus.Active
            or SubscriptionStatus.Canceling
            or SubscriptionStatus.PastDue;
}
