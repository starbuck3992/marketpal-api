using MarketPal.Domain.Investors;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MarketPal.Infrastructure.Persistence.Configurations.Investors;

public class FilerHoldingConfiguration : IEntityTypeConfiguration<FilerHolding>
{
    public void Configure(EntityTypeBuilder<FilerHolding> builder)
    {
        builder.ToTable("holdings", "investors");

        builder.HasKey(e => e.Id);

        builder.Property(e => e.Cusip).IsRequired().HasMaxLength(16);
        builder.Property(e => e.Symbol).HasMaxLength(20);
        builder.Property(e => e.NameOfIssuer).IsRequired().HasMaxLength(256);
        builder.Property(e => e.PutCallShare).IsRequired().HasMaxLength(12).HasDefaultValue("COMMON");
        builder.Property(e => e.FirstAddedQuarter).HasMaxLength(8);
        builder.Property(e => e.Action).HasMaxLength(12);

        builder.Property(e => e.Shares).HasPrecision(24, 4);
        builder.Property(e => e.ValueUsd).HasPrecision(24, 2);
        builder.Property(e => e.SharesDelta).HasPrecision(24, 4);
        builder.Property(e => e.AvgPricePaid).HasPrecision(18, 4);
        builder.Property(e => e.QuarterEndPrice).HasPrecision(18, 4);

        builder.Property(e => e.WeightPct).HasPrecision(18, 6);
        builder.Property(e => e.LastWeightPct).HasPrecision(18, 6);
        builder.Property(e => e.ChangeInWeightPct).HasPrecision(18, 6);
        builder.Property(e => e.OwnershipPct).HasPrecision(18, 6);
        builder.Property(e => e.ChangeInOwnershipPct).HasPrecision(18, 6);

        builder.HasIndex(e => new { e.FilerId, e.Year, e.Quarter, e.Cusip, e.PutCallShare }).IsUnique();
        builder.HasIndex(e => new { e.StockId, e.Year, e.Quarter });
        // Mirrors the StockId index — stock-scoped queries filter (StockId == x || Symbol == t),
        // and Postgres needs both branches indexed to BitmapOr instead of seq-scanning.
        builder.HasIndex(e => new { e.Symbol, e.Year, e.Quarter });
        builder.HasIndex(e => new { e.Cusip, e.Year, e.Quarter });
        builder.HasIndex(e => new { e.FilerId, e.StockId, e.Year, e.Quarter });

        builder.HasOne(e => e.Stock)
            .WithMany()
            .HasForeignKey(e => e.StockId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
