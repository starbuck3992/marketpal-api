using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Common.Models.Stripe;
using MarketPal.Application.Common.Settings;
using MarketPal.Domain.Billing;
using Microsoft.Extensions.Options;
using Stripe;
using StripeCheckout = Stripe.Checkout;
using StripePortal = Stripe.BillingPortal;
using StripeSubscription = Stripe.Subscription;

namespace MarketPal.Infrastructure.ExternalApis.Stripe;

public class StripeService : IStripeService
{
    private readonly StripeOptions _options;
    private readonly StripeClient _client;

    public StripeService(IOptions<StripeOptions> options)
    {
        _options = options.Value;

        if (string.IsNullOrEmpty(_options.SecretKey))
            throw new InvalidOperationException("Stripe:SecretKey is not configured.");

        _client = new StripeClient(_options.SecretKey);
    }

    public async Task<string> CreateCheckoutSessionAsync(
        string? customerEmail,
        SubscriptionPlan plan,
        bool applyPatreonCoupon,
        Guid userId,
        string successUrl,
        string cancelUrl,
        CancellationToken ct = default)
    {
        if (!_options.Tiers.TryGetValue(plan, out var tier) || string.IsNullOrEmpty(tier.PriceId))
            throw new InvalidOperationException($"Stripe price for plan {plan} is not configured.");

        var sessionOptions = new StripeCheckout.SessionCreateOptions
        {
            Mode = "subscription",
            ClientReferenceId = userId.ToString(),
            LineItems =
            [
                new StripeCheckout.SessionLineItemOptions
                {
                    Price = tier.PriceId,
                    Quantity = 1
                }
            ],
            SuccessUrl = successUrl,
            CancelUrl = cancelUrl
        };

        if (!string.IsNullOrEmpty(customerEmail))
            sessionOptions.CustomerEmail = customerEmail;

        if (applyPatreonCoupon)
        {
            if (string.IsNullOrEmpty(_options.PatreonCouponId))
                throw new InvalidOperationException(
                    "Stripe:PatreonCouponId is not configured but applyPatreonCoupon=true.");

            sessionOptions.Discounts =
            [
                new StripeCheckout.SessionDiscountOptions { Coupon = _options.PatreonCouponId }
            ];
        }

        var service = new StripeCheckout.SessionService(_client);
        var session = await service.CreateAsync(sessionOptions, cancellationToken: ct);
        return session.Url;
    }

    public async Task<string> CreatePortalSessionAsync(
        string stripeCustomerId,
        string returnUrl,
        bool usePatreonConfig,
        CancellationToken ct = default)
    {
        var configId = usePatreonConfig ? _options.Portal.PatreonConfigId : _options.Portal.DefaultConfigId;

        var sessionOptions = new StripePortal.SessionCreateOptions
        {
            Customer = stripeCustomerId,
            ReturnUrl = returnUrl
        };

        // Optional — when empty, Stripe falls back to the account's default portal config.
        // We only set it explicitly when the appsettings entry is populated.
        if (!string.IsNullOrEmpty(configId))
            sessionOptions.Configuration = configId;

        var service = new StripePortal.SessionService(_client);
        var session = await service.CreateAsync(sessionOptions, cancellationToken: ct);
        return session.Url;
    }

    public ParsedStripeEvent? ParseWebhookEvent(string payload, string signature)
    {
        if (string.IsNullOrEmpty(_options.WebhookSecret))
            throw new InvalidOperationException("Stripe:WebhookSecret is not configured.");

        Event stripeEvent;
        try
        {
            // throwOnApiVersionMismatch: false — Stripe.net pins to a newer API version than
            // the account default. Our handler only reads a stable subset of fields that
            // haven't changed across versions, so we tolerate the mismatch rather than force
            // an account-wide API upgrade.
            stripeEvent = EventUtility.ConstructEvent(payload, signature, _options.WebhookSecret,
                throwOnApiVersionMismatch: false);
        }
        catch (StripeException)
        {
            return null;
        }

        StripeSubscriptionData? subscription = null;
        StripeCheckoutSessionData? checkoutSession = null;

        switch (stripeEvent.Data.Object)
        {
            case StripeSubscription sub:
                subscription = ToSubscriptionData(sub);
                break;
            case StripeCheckout.Session session:
                checkoutSession = ToCheckoutSessionData(session);
                break;
        }

        return new ParsedStripeEvent(
            stripeEvent.Id,
            stripeEvent.Type,
            payload,
            subscription,
            checkoutSession);
    }

    public async Task<StripeSubscriptionData> GetSubscriptionAsync(
        string subscriptionId,
        CancellationToken ct = default)
    {
        var service = new SubscriptionService(_client);
        var sub = await service.GetAsync(subscriptionId, cancellationToken: ct);
        return ToSubscriptionData(sub);
    }

    public async Task AttachPatreonCouponAsync(string subscriptionId, CancellationToken ct = default)
    {
        if (string.IsNullOrEmpty(_options.PatreonCouponId))
            throw new InvalidOperationException("Stripe:PatreonCouponId is not configured.");

        var service = new SubscriptionService(_client);
        await service.UpdateAsync(
            subscriptionId,
            new SubscriptionUpdateOptions
            {
                Discounts = [new SubscriptionDiscountOptions { Coupon = _options.PatreonCouponId }]
            },
            cancellationToken: ct);
    }

    public async Task RemovePatreonCouponAsync(string subscriptionId, CancellationToken ct = default)
    {
        var service = new SubscriptionService(_client);
        await service.UpdateAsync(
            subscriptionId,
            new SubscriptionUpdateOptions
            {
                Discounts = []
            },
            cancellationToken: ct);
    }

    private static StripeSubscriptionData ToSubscriptionData(StripeSubscription sub)
    {
        // Stripe API 2025+ moved period info to subscription items. Items.Data[0] is the
        // active line — we only sell single-item subs so this is unambiguous.
        var firstItem = sub.Items?.Data.FirstOrDefault();
        var priceId = firstItem?.Price?.Id ?? string.Empty;
        var periodEnd = firstItem?.CurrentPeriodEnd;

        return new StripeSubscriptionData(
            sub.Id,
            sub.CustomerId,
            priceId,
            sub.Status,
            periodEnd,
            sub.CancelAt);
    }

    private static StripeCheckoutSessionData ToCheckoutSessionData(StripeCheckout.Session session)
    {
        Guid? userId = Guid.TryParse(session.ClientReferenceId, out var parsed) ? parsed : null;
        return new StripeCheckoutSessionData(session.SubscriptionId, session.CustomerId, userId);
    }
}
