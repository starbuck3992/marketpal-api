namespace MarketPal.Application.Common.Models.Stripe;

/// <summary>
/// Data extracted from a <c>checkout.session.completed</c> event.
/// <see cref="UserId"/> is parsed from <c>client_reference_id</c> — we set this when
/// creating the checkout session so we know which app user paid.
/// </summary>
public record StripeCheckoutSessionData(
    string? SubscriptionId,
    string? CustomerId,
    Guid? UserId);
