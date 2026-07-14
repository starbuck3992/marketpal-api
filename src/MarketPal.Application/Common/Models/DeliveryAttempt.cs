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

/// <summary>
/// One send attempt's result. <see cref="Error"/> is a short technical reason — never PII.
/// <see cref="RateLimited"/> flags a provider 429 so the caller can stop hammering that channel for
/// the rest of the batch (it is still a transient failure for retry purposes).
/// </summary>
public record DeliveryAttempt(DeliverySendResult Result, string? Error = null, bool RateLimited = false)
{
    public static readonly DeliveryAttempt Ok = new(DeliverySendResult.Sent);
    public static DeliveryAttempt Transient(string error) => new(DeliverySendResult.TransientFailure, error);
    public static DeliveryAttempt Permanent(string error) => new(DeliverySendResult.PermanentFailure, error);
    public static DeliveryAttempt RateLimit(string error) => new(DeliverySendResult.TransientFailure, error, true);
}
