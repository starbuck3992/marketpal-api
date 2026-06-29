using MarketPal.Domain.Market;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MarketPal.Infrastructure.Persistence.Configurations.Market;

public class StockImportStateConfiguration : IEntityTypeConfiguration<StockImportState>
{
    public void Configure(EntityTypeBuilder<StockImportState> builder)
    {
        builder.ToTable("stock_import_state", "market");

        builder.HasKey(e => e.Id);

        builder.Property(e => e.DataType).IsRequired().HasMaxLength(50);

        // One freshness marker per (stock, data type) — also the lookup/upsert key.
        builder.HasIndex(e => new { e.StockId, e.DataType }).IsUnique();

        // FK to the stock (one-way, no navigation). Markers are meaningless without their stock.
        builder.HasOne<Stock>()
            .WithMany()
            .HasForeignKey(e => e.StockId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
