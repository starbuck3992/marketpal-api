namespace MarketPal.Application.Common.Models;

/// <summary>
/// Outcome of one outbound send attempt. Transient failures (429, 5xx, network) are retried with
/// backoff by the delivery job; permanent failures (closed DMs, invalid address) are not.
/// </summary>
public enum DeliverySendResult
{
    Sent,
    TransientFailure,
    PermanentFailure
}

/// <summary>One send attempt's result. <see cref="Error"/> is a short technical reason — never PII.</summary>
public record DeliveryAttempt(DeliverySendResult Result, string? Error = null)
{
    public static readonly DeliveryAttempt Ok = new(DeliverySendResult.Sent);
    public static DeliveryAttempt Transient(string error) => new(DeliverySendResult.TransientFailure, error);
    public static DeliveryAttempt Permanent(string error) => new(DeliverySendResult.PermanentFailure, error);
}
