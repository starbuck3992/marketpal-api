using MarketPal.Domain.Alerts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MarketPal.Infrastructure.Persistence.Configurations.Alerts;

public class AlertWatermarkConfiguration : IEntityTypeConfiguration<AlertWatermark>
{
    public void Configure(EntityTypeBuilder<AlertWatermark> builder)
    {
        builder.ToTable("alert_watermarks", "alerts");

        builder.HasKey(e => e.Id);

        builder.Property(e => e.DataType).IsRequired().HasMaxLength(30);

        // One cursor per (stock, dataType). Loose-coupled to the stock (no FK), like StockImportState.
        builder.HasIndex(e => new { e.StockId, e.DataType }).IsUnique();
    }
}
