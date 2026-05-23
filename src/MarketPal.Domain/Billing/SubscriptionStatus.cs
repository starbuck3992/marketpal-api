namespace MarketPal.Domain.Billing;

public enum SubscriptionStatus
{
    Incomplete,
    Active,
    Canceling,
    PastDue,
    Canceled,
    Unpaid
}
