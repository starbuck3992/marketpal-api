namespace MarketPal.Application.Common.Models.Stripe;

/// <summary>
/// Domain-neutral subscription snapshot extracted from a Stripe webhook event.
/// Status is the raw Stripe string ("active", "past_due", "canceled", ...);
/// the handler maps it to <see cref="MarketPal.Domain.Billing.SubscriptionStatus"/>.
/// </summary>
public record StripeSubscriptionData(
    string SubscriptionId,
    string CustomerId,
    string PriceId,
    string Status,
    DateTime? CurrentPeriodEnd,
    bool CancelAtPeriodEnd);
