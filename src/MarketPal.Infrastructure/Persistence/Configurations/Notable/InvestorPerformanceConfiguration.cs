using MarketPal.Domain.Notable;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MarketPal.Infrastructure.Persistence.Configurations.Notable;

public class InvestorPerformanceConfiguration : IEntityTypeConfiguration<InvestorPerformance>
{
    public void Configure(EntityTypeBuilder<InvestorPerformance> builder)
    {
        builder.ToTable("investor_performance", "notable");

        builder.HasKey(e => e.Id);

        builder.Property(e => e.LastQuarter).HasMaxLength(8);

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

        // 1:1 with NotableInvestor
        builder.HasIndex(e => e.NotableInvestorId).IsUnique();
    }
}
