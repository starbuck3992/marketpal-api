using MarketPal.Domain.Financials;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MarketPal.Infrastructure.Persistence.Configurations.Financials;

public class AnalystEstimateConfiguration : IEntityTypeConfiguration<AnalystEstimate>
{
    public void Configure(EntityTypeBuilder<AnalystEstimate> builder)
    {
        builder.ToTable("analyst_estimates", "financials");
        builder.HasKey(e => e.Id);

        builder.Property(e => e.Period)
            .IsRequired()
            .HasMaxLength(5);

        builder.Property(e => e.RevenueLow).HasPrecision(24, 2);
        builder.Property(e => e.RevenueHigh).HasPrecision(24, 2);
        builder.Property(e => e.RevenueAvg).HasPrecision(24, 2);
        builder.Property(e => e.EbitdaLow).HasPrecision(24, 2);
        builder.Property(e => e.EbitdaHigh).HasPrecision(24, 2);
        builder.Property(e => e.EbitdaAvg).HasPrecision(24, 2);
        builder.Property(e => e.EbitLow).HasPrecision(24, 2);
        builder.Property(e => e.EbitHigh).HasPrecision(24, 2);
        builder.Property(e => e.EbitAvg).HasPrecision(24, 2);
        builder.Property(e => e.NetIncomeLow).HasPrecision(24, 2);
        builder.Property(e => e.NetIncomeHigh).HasPrecision(24, 2);
        builder.Property(e => e.NetIncomeAvg).HasPrecision(24, 2);
        builder.Property(e => e.SgaExpenseLow).HasPrecision(24, 2);
        builder.Property(e => e.SgaExpenseHigh).HasPrecision(24, 2);
        builder.Property(e => e.SgaExpenseAvg).HasPrecision(24, 2);
        builder.Property(e => e.EpsAvg).HasPrecision(18, 6);
        builder.Property(e => e.EpsHigh).HasPrecision(18, 6);
        builder.Property(e => e.EpsLow).HasPrecision(18, 6);

        builder.HasIndex(e => new { e.StockId, e.FiscalYear, e.Period })
            .IsUnique();

        builder.HasOne(e => e.Stock)
            .WithMany(s => s.AnalystEstimates)
            .HasForeignKey(e => e.StockId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
