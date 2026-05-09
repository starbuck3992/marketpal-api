using MarketPal.Domain.Billing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MarketPal.Infrastructure.Persistence.Configurations.Billing;

public class StripeWebhookEventConfiguration : IEntityTypeConfiguration<StripeWebhookEvent>
{
    public void Configure(EntityTypeBuilder<StripeWebhookEvent> builder)
    {
        builder.ToTable("stripe_webhook_events", "billing");

        builder.HasKey(e => e.Id);

        builder.Property(e => e.StripeEventId).IsRequired().HasMaxLength(100);
        builder.Property(e => e.EventType).IsRequired().HasMaxLength(100);

        builder.Property(e => e.Payload)
            .IsRequired()
            .HasColumnType("jsonb");

        // UNIQUE — drives webhook idempotency: if Stripe retries an event we've already seen,
        // the insert fails and we skip processing.
        builder.HasIndex(e => e.StripeEventId).IsUnique();

        // "Show me unprocessed events" — for debugging/replay.
        builder.HasIndex(e => new { e.ProcessedAt, e.CreatedAt });
    }
}
