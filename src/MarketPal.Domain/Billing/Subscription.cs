using MarketPal.Domain.Auth;
using MarketPal.Domain.Common;

namespace MarketPal.Domain.Billing;

public class Subscription : BaseEntity
{
    public Guid UserId { get; set; }
    public required SubscriptionPlan Plan { get; set; }
    public required string StripeCustomerId { get; set; }
    public required string StripeSubscriptionId { get; set; }
    public required string StripePriceId { get; set; }
    public required SubscriptionStatus Status { get; set; }
    public DateTime? CurrentPeriodEnd { get; set; }

    /// <summary>
    /// Set when the user has scheduled the subscription to cancel at a future timestamp.
    /// Stripe uses this in place of the legacy cancel_at_period_end boolean (which we
    /// no longer track) — null means the subscription is not pending cancellation.
    /// </summary>
    public DateTime? CancelAt { get; set; }

    public User User { get; set; } = null!;
}
