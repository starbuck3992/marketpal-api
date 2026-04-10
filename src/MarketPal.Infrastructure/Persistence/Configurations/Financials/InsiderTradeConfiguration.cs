using MarketPal.Domain.Financials;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MarketPal.Infrastructure.Persistence.Configurations.Financials;

public class InsiderTradeConfiguration : IEntityTypeConfiguration<InsiderTrade>
{
    public void Configure(EntityTypeBuilder<InsiderTrade> builder)
    {
        builder.ToTable("insider_trades", "financials");

        builder.HasKey(e => e.Id);

        builder.HasIndex(e => new { e.StockId, e.Url, e.SecuritiesTransacted, e.TransactionDate, e.SecurityName })
            .IsUnique();
        builder.HasIndex(e => new { e.StockId, e.TransactionDate });

        builder.Property(e => e.ReportingCik).IsRequired().HasMaxLength(20);
        builder.Property(e => e.CompanyCik).HasMaxLength(20);
        builder.Property(e => e.TransactionType).IsRequired().HasMaxLength(100);
        builder.Property(e => e.ReportingName).IsRequired().HasMaxLength(200);
        builder.Property(e => e.TypeOfOwner).IsRequired().HasMaxLength(200);
        builder.Property(e => e.AcquisitionOrDisposition).IsRequired().HasMaxLength(5);
        builder.Property(e => e.DirectOrIndirect).IsRequired().HasMaxLength(5);
        builder.Property(e => e.FormType).IsRequired().HasMaxLength(10);
        builder.Property(e => e.SecuritiesOwned).HasPrecision(18, 4);
        builder.Property(e => e.SecuritiesTransacted).HasPrecision(18, 4);
        builder.Property(e => e.Price).HasPrecision(18, 4);
        builder.Property(e => e.SecurityName).HasMaxLength(200);
        builder.Property(e => e.Url).IsRequired().HasMaxLength(2048);

        builder.HasOne(e => e.Stock)
            .WithMany(s => s.InsiderTrades)
            .HasForeignKey(e => e.StockId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
