using MarketPal.Domain.Investors;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MarketPal.Infrastructure.Persistence.Configurations.Investors;

public class FilerPerformanceConfiguration : IEntityTypeConfiguration<FilerPerformance>
{
    public void Configure(EntityTypeBuilder<FilerPerformance> builder)
    {
        builder.ToTable("performance", "investors");

        builder.HasKey(e => e.Id);

        builder.Property(e => e.LastQuarter).HasMaxLength(8);

        builder.Property(e => e.MarketValue).HasPrecision(24, 2);
        builder.Property(e => e.AverageHoldingPeriodQuarters).HasPrecision(18, 6);
        builder.Property(e => e.Turnover).HasPrecision(18, 6);

        builder.Property(e => e.Performance1Year).HasPrecision(18, 6);
        builder.Property(e => e.Performance3Year).HasPrecision(18, 6);
        builder.Property(e => e.Performance5Year).HasPrecision(18, 6);
        builder.Property(e => e.PerformanceSinceInception).HasPrecision(18, 6);

        builder.Property(e => e.PerfVsSpy1Year).HasPrecision(18, 6);
        builder.Property(e => e.PerfVsSpy3Year).HasPrecision(18, 6);
        builder.Property(e => e.PerfVsSpy5Year).HasPrecision(18, 6);
        builder.Property(e => e.PerfVsSpySinceInception).HasPrecision(18, 6);

        builder.HasIndex(e => e.FilerId).IsUnique();
    }
}
