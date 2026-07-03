using MarketPal.Domain.Investors;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MarketPal.Infrastructure.Persistence.Configurations.Investors;

public class FilerPerformancePointConfiguration : IEntityTypeConfiguration<FilerPerformancePoint>
{
    public void Configure(EntityTypeBuilder<FilerPerformancePoint> builder)
    {
        builder.ToTable("performance_points", "investors");

        builder.HasKey(e => e.Id);

        builder.Property(e => e.ReturnPct).HasPrecision(18, 6);
        builder.Property(e => e.VsSpyPct).HasPrecision(18, 6);
        builder.Property(e => e.MarketValue).HasPrecision(24, 2);

        builder.HasIndex(e => new { e.FilerId, e.Year, e.Quarter }).IsUnique();

        builder.HasOne(e => e.Filer)
            .WithMany()
            .HasForeignKey(e => e.FilerId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
