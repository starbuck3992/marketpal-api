using MarketPal.Domain.Common;

namespace MarketPal.Domain.Billing;

public class StripeWebhookEvent : BaseEntity
{
    public required string StripeEventId { get; set; }
    public required string EventType { get; set; }
    public required string Payload { get; set; }
    public DateTime? ProcessedAt { get; set; }
    public string? ProcessingError { get; set; }
}
