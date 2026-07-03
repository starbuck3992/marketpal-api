using MarketPal.Domain.Investors;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MarketPal.Infrastructure.Persistence.Configurations.Investors;

public class StockPositionsSummaryConfiguration : IEntityTypeConfiguration<StockPositionsSummary>
{
    public void Configure(EntityTypeBuilder<StockPositionsSummary> builder)
    {
        builder.ToTable("stock_positions_summaries", "investors");

        builder.HasKey(e => e.Id);

        builder.Property(e => e.Symbol).IsRequired().HasMaxLength(20);

        builder.Property(e => e.NumberOf13FShares).HasPrecision(24, 4);
        builder.Property(e => e.TotalInvested).HasPrecision(24, 2);
        builder.Property(e => e.OwnershipPercent).HasPrecision(18, 6);
        builder.Property(e => e.TotalCalls).HasPrecision(24, 4);
        builder.Property(e => e.TotalPuts).HasPrecision(24, 4);
        builder.Property(e => e.PutCallRatio).HasPrecision(18, 6);

        builder.HasIndex(e => new { e.Symbol, e.Year, e.Quarter }).IsUnique();

        builder.HasOne(e => e.Stock)
            .WithMany()
            .HasForeignKey(e => e.StockId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
