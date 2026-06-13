using MarketPal.Domain.Notable;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MarketPal.Infrastructure.Persistence.Configurations.Notable;

public class InvestorPortfolioConfiguration : IEntityTypeConfiguration<InvestorPortfolio>
{
    public void Configure(EntityTypeBuilder<InvestorPortfolio> builder)
    {
        builder.ToTable("investor_portfolios", "notable");

        builder.HasKey(e => e.Id);

        builder.Property(e => e.Cusip).IsRequired().HasMaxLength(16);
        builder.Property(e => e.Symbol).HasMaxLength(20);
        builder.Property(e => e.NameOfIssuer).IsRequired().HasMaxLength(256);
        builder.Property(e => e.PutCallShare).IsRequired().HasMaxLength(12);
        builder.Property(e => e.FirstAddedQuarter).HasMaxLength(8);

        builder.Property(e => e.WeightPct).HasPrecision(18, 6);
        builder.Property(e => e.ChangeQoQPct).HasPrecision(18, 6);

        builder.HasIndex(e => new { e.NotableInvestorId, e.Year, e.Quarter });
        builder.HasIndex(e => new { e.Cusip, e.Year, e.Quarter });
        builder.HasIndex(e => new { e.StockId, e.Year, e.Quarter });
        builder.HasIndex(e => new { e.NotableInvestorId, e.Year, e.Quarter, e.Cusip, e.PutCallShare }).IsUnique();

        builder.HasOne(e => e.Stock)
            .WithMany()
            .HasForeignKey(e => e.StockId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
