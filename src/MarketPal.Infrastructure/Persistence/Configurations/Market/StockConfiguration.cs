using MarketPal.Domain.Market;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MarketPal.Infrastructure.Persistence.Configurations.Market;

public class StockConfiguration : IEntityTypeConfiguration<Stock>
{
    public void Configure(EntityTypeBuilder<Stock> builder)
    {
        builder.ToTable("stocks", "market");

        builder.HasKey(s => s.Id);

        builder.Property(s => s.Ticker)
            .IsRequired()
            .HasMaxLength(20);

        builder.Property(s => s.Name)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(s => s.Exchange)
            .HasMaxLength(50);

        builder.Property(s => s.ExchangeFullName)
            .HasMaxLength(100);

        builder.Property(s => s.Currency)
            .HasMaxLength(10);

        builder.Property(s => s.Sector)
            .HasMaxLength(100);

        builder.Property(s => s.Industry)
            .HasMaxLength(100);

        builder.Property(s => s.Country)
            .HasMaxLength(100);

        builder.Property(s => s.Cik)
            .HasMaxLength(20);

        builder.Property(s => s.Isin)
            .HasMaxLength(20);

        builder.Property(s => s.Cusip)
            .HasMaxLength(20);

        builder.Property(s => s.LogoUrl)
            .HasMaxLength(500);

        // Unique index on ticker
        builder.HasIndex(s => s.Ticker)
            .IsUnique();

        // Relationships
        builder.HasOne(s => s.Quote)
            .WithOne(q => q.Stock)
            .HasForeignKey<StockQuote>(q => q.StockId);

        builder.HasOne(s => s.Profile)
            .WithOne(p => p.Stock)
            .HasForeignKey<CompanyProfile>(p => p.StockId);
    }
}