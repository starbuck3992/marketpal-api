using MarketPal.Domain.Investors;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MarketPal.Infrastructure.Persistence.Configurations.Investors;

public class StockHolderConfiguration : IEntityTypeConfiguration<StockHolder>
{
    public void Configure(EntityTypeBuilder<StockHolder> builder)
    {
        builder.ToTable("stock_holders", "investors");

        builder.HasKey(e => e.Id);

        builder.Property(e => e.Symbol).IsRequired().HasMaxLength(20);
        builder.Property(e => e.Cik).IsRequired().HasMaxLength(10);
        builder.Property(e => e.InvestorName).IsRequired().HasMaxLength(256);
        builder.Property(e => e.Cusip).IsRequired().HasMaxLength(16);
        builder.Property(e => e.PutCallShare).IsRequired().HasMaxLength(12);

        builder.Property(e => e.Shares).HasPrecision(24, 4);
        builder.Property(e => e.SharesDelta).HasPrecision(24, 4);
        builder.Property(e => e.ValueUsd).HasPrecision(24, 2);
        builder.Property(e => e.WeightPct).HasPrecision(18, 6);
        builder.Property(e => e.ChangeInWeightPct).HasPrecision(18, 6);
        builder.Property(e => e.OwnershipPct).HasPrecision(18, 6);
        builder.Property(e => e.AvgPricePaid).HasPrecision(18, 4);
        builder.Property(e => e.QuarterEndPrice).HasPrecision(18, 4);

        // Same holder can appear per CUSIP and per put/call/share leg within one symbol-quarter.
        builder.HasIndex(e => new { e.Symbol, e.Year, e.Quarter, e.Cik, e.Cusip, e.PutCallShare }).IsUnique();
        // Paged reads: filter (Symbol, Year, Quarter), order by ValueUsd desc.
        builder.HasIndex(e => new { e.Symbol, e.Year, e.Quarter, e.ValueUsd });

        builder.HasOne(e => e.Stock)
            .WithMany()
            .HasForeignKey(e => e.StockId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
