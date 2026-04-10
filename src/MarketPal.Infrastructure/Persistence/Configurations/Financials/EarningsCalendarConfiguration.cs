using MarketPal.Domain.Financials;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MarketPal.Infrastructure.Persistence.Configurations.Financials;

public class EarningsCalendarConfiguration : IEntityTypeConfiguration<EarningsCalendar>
{
    public void Configure(EntityTypeBuilder<EarningsCalendar> builder)
    {
        builder.ToTable("earnings_calendar", "financials");
        builder.HasKey(e => e.Id);

        builder.Property(e => e.EpsActual).HasPrecision(18, 6);
        builder.Property(e => e.EpsEstimated).HasPrecision(18, 6);
        builder.Property(e => e.RevenueActual).HasPrecision(24, 2);
        builder.Property(e => e.RevenueEstimated).HasPrecision(24, 2);
        builder.Property(e => e.AnnouncementTime).HasMaxLength(5);

        builder.HasIndex(e => new { e.StockId, e.Date })
            .IsUnique();

        builder.HasIndex(e => e.Date);

        builder.HasOne(e => e.Stock)
            .WithMany(s => s.EarningsCalendars)
            .HasForeignKey(e => e.StockId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
