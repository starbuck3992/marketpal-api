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
    public bool CancelAtPeriodEnd { get; set; }

    public User User { get; set; } = null!;
}
