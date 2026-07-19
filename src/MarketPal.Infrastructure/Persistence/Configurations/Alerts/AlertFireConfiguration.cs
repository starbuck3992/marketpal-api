using MarketPal.Domain.Alerts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MarketPal.Infrastructure.Persistence.Configurations.Alerts;

public class AlertFireConfiguration : IEntityTypeConfiguration<AlertFire>
{
    public void Configure(EntityTypeBuilder<AlertFire> builder)
    {
        builder.ToTable("alert_fires", "alerts");

        builder.HasKey(e => e.Id);

        builder.Property(e => e.EventKey).IsRequired().HasMaxLength(200);
        builder.Property(e => e.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(e => e.ObservedValue).HasPrecision(24, 6);
        builder.Property(e => e.ThresholdValueAtFire).HasPrecision(24, 6);
        builder.Property(e => e.FiredForPeriod).HasMaxLength(20);
        builder.Property(e => e.DeliveryChannelsSnapshot).IsRequired().HasMaxLength(50);

        builder.Property(e => e.AttemptCount).IsRequired().HasDefaultValue(0);
        builder.Property(e => e.LastError).HasMaxLength(500);

        // Exactly-once guard: one fire per (alert, triggering event).
        builder.HasIndex(e => new { e.AlertId, e.EventKey }).IsUnique();

        // Card 3's outbox drain: pending fires oldest-first.
        builder.HasIndex(e => new { e.Status, e.TriggeredAt });

        // GET /alerts/fires: a user's notification history, newest-first.
        builder.HasIndex(e => new { e.UserId, e.TriggeredAt });

        builder.HasOne(e => e.Alert)
            .WithMany()
            .HasForeignKey(e => e.AlertId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
