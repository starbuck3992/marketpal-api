using MarketPal.Application.Common.Models;

namespace MarketPal.Application.Common.Interfaces;

/// <summary>
/// Transactional email sending (role-named — the provider behind it can change). Never throws for
/// delivery problems; failures come back as a typed <see cref="DeliveryAttempt"/> so the caller
/// decides retry-vs-fail. Callers must never log the recipient address.
/// </summary>
public interface IEmailSender
{
    /// <summary>
    /// Sends one HTML email. <paramref name="idempotencyKey"/> is passed to the provider so a
    /// crash-replay of the same attempt cannot double-send.
    /// </summary>
    Task<DeliveryAttempt> SendAsync(
        string toEmail, string subject, string html, string idempotencyKey, CancellationToken ct = default);
}
