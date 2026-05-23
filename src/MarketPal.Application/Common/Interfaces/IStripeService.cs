using MarketPal.Application.Common.Models.Stripe;
using MarketPal.Domain.Billing;

namespace MarketPal.Application.Common.Interfaces;

public interface IStripeService
{
    /// <summary>
    /// Creates a hosted Checkout Session for a new subscription. The returned URL
    /// is where the user should be redirected. <paramref name="userId"/> is round-tripped
    /// via <c>client_reference_id</c> so the subsequent webhook can identify the app user.
    /// </summary>
    Task<string> CreateCheckoutSessionAsync(
        string? customerEmail,
        SubscriptionPlan plan,
        bool applyPatreonCoupon,
        Guid userId,
        string successUrl,
        string cancelUrl,
        CancellationToken ct = default);

    /// <summary>
    /// Creates a Customer Portal session — Stripe-hosted UI for the user to upgrade,
    /// downgrade, cancel, or update payment method. Pass <paramref name="usePatreonConfig"/>
    /// for Patreon members so the portal hides Tier1 (which they already get free).
    /// </summary>
    Task<string> CreatePortalSessionAsync(
        string stripeCustomerId,
        string returnUrl,
        bool usePatreonConfig,
        CancellationToken ct = default);

    /// <summary>
    /// Verifies the Stripe-Signature header against the raw payload using the webhook
    /// secret, then parses the event. Returns null if the signature is invalid.
    /// </summary>
    ParsedStripeEvent? ParseWebhookEvent(string payload, string signature);

    /// <summary>
    /// Fetches a subscription by ID. Used in the <c>checkout.session.completed</c>
    /// flow because the checkout event itself doesn't carry price/period info.
    /// </summary>
    Task<StripeSubscriptionData> GetSubscriptionAsync(string subscriptionId, CancellationToken ct = default);

    /// <summary>
    /// Attaches the Patreon coupon to an existing subscription. Idempotent on Stripe's side.
    /// </summary>
    Task AttachPatreonCouponAsync(string subscriptionId, CancellationToken ct = default);

    /// <summary>
    /// Removes any discount/coupon from an existing subscription. Idempotent.
    /// </summary>
    Task RemovePatreonCouponAsync(string subscriptionId, CancellationToken ct = default);
}
