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

        builder.Property(s => s.AssetType)
            .HasConversion<string>()
            .HasMaxLength(10)
            .IsRequired()
            .HasDefaultValue(AssetType.Stock);

        // Unique index on ticker
        builder.HasIndex(s => s.Ticker)
            .IsUnique();

        // Non-unique (nullable, and dirty data possible) — supports CUSIP-based
        // holding linkage, which survives ticker renames.
        builder.HasIndex(s => s.Cusip);

        // Relationships
        builder.HasOne(s => s.Quote)
            .WithOne(q => q.Stock)
            .HasForeignKey<StockQuote>(q => q.StockId);

        builder.HasOne(s => s.Profile)
            .WithOne(p => p.Stock)
            .HasForeignKey<CompanyProfile>(p => p.StockId);

        // Seed the S&P 500 Total Return index (^SP500TR) as an Index-typed instrument.
        // Ingested for benchmark price history (market.historical_prices) and excluded from
        // equity-facing surfaces via AssetType. Fixed Id/timestamps keep the seed deterministic.
        builder.HasData(new Stock
        {
            Id = KnownStocks.Sp500TrId,
            Ticker = KnownStocks.Sp500TrTicker,
            Name = "S&P 500 (Total Return)",
            Exchange = "INDEX",
            ExchangeFullName = "S&P Global Index",
            Currency = "USD",
            Sector = "Index",
            Industry = "Index",
            Country = "US",
            IsEtf = false,
            IsAdr = false,
            IsFund = false,
            IsActive = true,
            AssetType = AssetType.Index,
            CreatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            UpdatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)
        });
    }
}