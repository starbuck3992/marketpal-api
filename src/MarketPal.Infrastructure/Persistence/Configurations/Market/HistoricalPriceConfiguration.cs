using MarketPal.Domain.Market;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MarketPal.Infrastructure.Persistence.Configurations.Market;

public class HistoricalPriceConfiguration : IEntityTypeConfiguration<HistoricalPrice>
{
    public void Configure(EntityTypeBuilder<HistoricalPrice> builder)
    {
        builder.ToTable("historical_prices", "market");

        builder.HasKey(e => e.Id);

        builder.Property(e => e.Price).HasPrecision(18, 4);

        builder.Property(e => e.Window)
            .HasConversion<string>()
            .HasMaxLength(10);

        // One price per instrument per window per date; leading StockId also serves date-range reads.
        builder.HasIndex(e => new { e.StockId, e.Window, e.Date }).IsUnique();

        builder.HasOne(e => e.Stock)
            .WithMany()
            .HasForeignKey(e => e.StockId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
