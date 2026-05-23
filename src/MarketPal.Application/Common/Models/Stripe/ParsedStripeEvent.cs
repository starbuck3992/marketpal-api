namespace MarketPal.Application.Common.Models.Stripe;

/// <summary>
/// Result of verifying + parsing a Stripe webhook event. <see cref="Subscription"/>
/// is populated for <c>customer.subscription.*</c> events; <see cref="CheckoutSession"/>
/// for <c>checkout.session.completed</c>; otherwise both are null.
/// </summary>
public record ParsedStripeEvent(
    string EventId,
    string EventType,
    string RawJson,
    StripeSubscriptionData? Subscription,
    StripeCheckoutSessionData? CheckoutSession);
