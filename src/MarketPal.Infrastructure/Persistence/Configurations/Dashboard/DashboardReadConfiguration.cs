using MarketPal.Domain.Dashboard;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MarketPal.Infrastructure.Persistence.Configurations.Dashboard;

public class DashboardReadConfiguration : IEntityTypeConfiguration<DashboardRead>
{
    public void Configure(EntityTypeBuilder<DashboardRead> builder)
    {
        builder.ToTable("dashboard_reads", "dashboard");

        builder.HasKey(e => e.Id);

        builder.Property(e => e.ItemType).IsRequired().HasMaxLength(30);

        // One read marker per (user, section, item). Presence = read; the unique index also makes the
        // batch lookup (UserId, ItemType, ItemId) an index seek.
        builder.HasIndex(e => new { e.UserId, e.ItemType, e.ItemId }).IsUnique();

        // FK to auth.users (cascade so markers vanish with the user). No FK to the event tables —
        // ItemId is polymorphic across sections (financials.earnings_calendar / financials.insider_trades).
        builder.HasOne<MarketPal.Domain.Auth.User>()
            .WithMany()
            .HasForeignKey(e => e.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
