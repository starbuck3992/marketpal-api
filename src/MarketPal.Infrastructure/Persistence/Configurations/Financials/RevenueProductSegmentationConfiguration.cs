using MarketPal.Domain.Financials;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MarketPal.Infrastructure.Persistence.Configurations.Financials;

public class RevenueProductSegmentationConfiguration : IEntityTypeConfiguration<RevenueProductSegmentation>
{
    public void Configure(EntityTypeBuilder<RevenueProductSegmentation> builder)
    {
        builder.ToTable("revenue_product_segmentation", "financials");

        builder.HasKey(e => e.Id);

        builder.Property(e => e.Period)
            .IsRequired()
            .HasMaxLength(5);

        builder.Property(e => e.ReportedCurrency)
            .HasMaxLength(10);

        builder.Property(e => e.SegmentName)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(e => e.Revenue).HasPrecision(24, 2);

        builder.HasIndex(e => new { e.StockId, e.FiscalYear, e.Period, e.SegmentName })
            .IsUnique();

        builder.HasOne(e => e.Stock)
            .WithMany(s => s.RevenueProductSegmentations)
            .HasForeignKey(e => e.StockId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
