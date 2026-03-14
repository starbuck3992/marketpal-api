using MarketPal.Domain.Financials;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MarketPal.Infrastructure.Persistence.Configurations.Financials;

public class RevenueGeographicSegmentationConfiguration : IEntityTypeConfiguration<RevenueGeographicSegmentation>
{
    public void Configure(EntityTypeBuilder<RevenueGeographicSegmentation> builder)
    {
        builder.ToTable("revenue_geographic_segmentation", "financials");
        builder.HasKey(e => e.Id);

        builder.Property(e => e.Period).IsRequired().HasMaxLength(5);
        builder.Property(e => e.ReportedCurrency).HasMaxLength(10);
        builder.Property(e => e.SegmentName).IsRequired().HasMaxLength(200);
        builder.Property(e => e.Revenue).HasPrecision(24, 2);

        builder.HasIndex(e => new { e.StockId, e.FiscalYear, e.Period, e.SegmentName })
            .IsUnique();

        builder.HasOne(e => e.Stock)
            .WithMany(s => s.RevenueGeographicSegmentations)
            .HasForeignKey(e => e.StockId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
