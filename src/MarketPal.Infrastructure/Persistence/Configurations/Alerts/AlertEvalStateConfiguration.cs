using MarketPal.Domain.Alerts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MarketPal.Infrastructure.Persistence.Configurations.Alerts;

public class AlertEvalStateConfiguration : IEntityTypeConfiguration<AlertEvalState>
{
    public void Configure(EntityTypeBuilder<AlertEvalState> builder)
    {
        builder.ToTable("alert_eval_states", "alerts");

        builder.HasKey(e => e.Id);

        builder.Property(e => e.LastEvaluatedValue).HasPrecision(24, 6);

        // One transition-state row per alert.
        builder.HasIndex(e => e.AlertId).IsUnique();

        builder.HasOne(e => e.Alert)
            .WithMany()
            .HasForeignKey(e => e.AlertId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
