using MarketPal.Domain.Billing;

namespace MarketPal.Application.Common.Settings;

public class StripeOptions
{
    public const string SectionName = "Stripe";

    public string SecretKey { get; set; } = string.Empty;
    public string WebhookSecret { get; set; } = string.Empty;
    public string PatreonCouponId { get; set; } = string.Empty;

    public Dictionary<SubscriptionPlan, TierConfig> Tiers { get; set; } = new();
}

public class TierConfig
{
    public string PriceId { get; set; } = string.Empty;
    public int Tokens { get; set; }
}
