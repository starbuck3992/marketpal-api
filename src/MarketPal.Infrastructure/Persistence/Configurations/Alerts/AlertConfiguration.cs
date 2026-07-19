using MarketPal.Domain.Alerts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MarketPal.Infrastructure.Persistence.Configurations.Alerts;

public class AlertConfiguration : IEntityTypeConfiguration<Alert>
{
    public void Configure(EntityTypeBuilder<Alert> builder)
    {
        builder.ToTable("alerts", "alerts");

        builder.HasKey(e => e.Id);

        builder.Property(e => e.Type)
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(e => e.Name).IsRequired().HasMaxLength(100);
        builder.Property(e => e.IsEnabled).IsRequired().HasDefaultValue(true);
        builder.Property(e => e.DeliveryChannels).IsRequired().HasMaxLength(50);

        // Metric-threshold fields — null for report-event alerts.
        builder.Property(e => e.MetricName).HasMaxLength(64);
        builder.Property(e => e.Operator)
            .HasConversion<string>()
            .HasMaxLength(20);
        builder.Property(e => e.ThresholdValue).HasPrecision(24, 6);
        builder.Property(e => e.Frequency)
            .HasConversion<string>()
            .HasMaxLength(10);

        // Report-event field — null for metric-threshold alerts.
        builder.Property(e => e.EventType)
            .HasConversion<string>()
            .HasMaxLength(20);

        // Report-event AI-summary toggle (default on; meaningless for metric alerts).
        builder.Property(e => e.GenerateAiSummary).IsRequired().HasDefaultValue(true);

        // A user's alert names are unique.
        builder.HasIndex(e => new { e.UserId, e.Name }).IsUnique();

        // No duplicate rule per user — partial unique index per alert kind.
        builder.HasIndex(e => new { e.UserId, e.StockId, e.MetricName, e.Operator, e.ThresholdValue, e.Frequency })
            .IsUnique()
            .HasFilter("\"Type\" = 'MetricThreshold'");

        builder.HasIndex(e => new { e.UserId, e.StockId, e.EventType })
            .IsUnique()
            .HasFilter("\"Type\" = 'ReportEvent'");

        // Evaluator lookup: find enabled alerts of a kind for a stock (and distinct alert-stocks per kind).
        builder.HasIndex(e => new { e.StockId, e.Type, e.IsEnabled });

        // Tier limits: count / reconcile a user's enabled alerts.
        builder.HasIndex(e => new { e.UserId, e.IsEnabled });

        builder.HasOne(e => e.User)
            .WithMany()
            .HasForeignKey(e => e.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(e => e.Stock)
            .WithMany()
            .HasForeignKey(e => e.StockId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
