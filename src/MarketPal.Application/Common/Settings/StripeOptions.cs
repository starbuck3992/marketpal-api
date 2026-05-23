using MarketPal.Domain.Billing;

namespace MarketPal.Application.Common.Settings;

public class StripeOptions
{
    public const string SectionName = "Stripe";

    public string SecretKey { get; set; } = string.Empty;
    public string WebhookSecret { get; set; } = string.Empty;
    public string PatreonCouponId { get; set; } = string.Empty;

    public Dictionary<SubscriptionPlan, TierConfig> Tiers { get; set; } = new();

    public PortalConfig Portal { get; set; } = new();
}

public class TierConfig
{
    public string PriceId { get; set; } = string.Empty;
    public int Tokens { get; set; }
}

public class PortalConfig
{
    /// <summary>Customer Portal configuration shown to non-Patreon users (all tiers switchable).</summary>
    public string DefaultConfigId { get; set; } = string.Empty;

    /// <summary>Customer Portal configuration shown to Patreon members (Tier1 hidden — they already get it free).</summary>
    public string PatreonConfigId { get; set; } = string.Empty;
}
