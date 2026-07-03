using MarketPal.Domain.Market;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MarketPal.Infrastructure.Persistence.Configurations.Market;

public class StockQuoteConfiguration : IEntityTypeConfiguration<StockQuote>
{
    public void Configure(EntityTypeBuilder<StockQuote> builder)
    {
        builder.ToTable("stock_quotes", "market");

        builder.HasKey(q => q.Id);

        builder.Property(q => q.Price)
            .HasPrecision(18, 4);
        
        builder.Property(q => q.DayLow)
            .HasPrecision(18, 4);
        
        builder.Property(q => q.DayHigh)
            .HasPrecision(18, 4);

        builder.Property(q => q.Change)
            .HasPrecision(18, 4);

        builder.Property(q => q.ChangePct)
            .HasPrecision(8, 4);

        builder.Property(q => q.MarketCap)
            .HasPrecision(24, 2);

        builder.Property(q => q.YearLow)
            .HasPrecision(18, 4);

        builder.Property(q => q.YearHigh)
            .HasPrecision(18, 4);

        builder.Property(q => q.SharesOutstanding)
            .HasPrecision(18, 4);
    }
}