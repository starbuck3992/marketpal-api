namespace MarketPal.Domain.Alerts;

/// <summary>
/// Delivery lifecycle of a fired alert. Card 2 only ever writes <see cref="Pending"/>;
/// Card 3 (delivery) transitions it to Sent/Failed. Stored as a string (see AlertFireConfiguration).
/// </summary>
public enum AlertFireStatus
{
    Pending,
    Sent,
    Failed
}
