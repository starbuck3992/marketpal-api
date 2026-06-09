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
        builder.Property(e => e.PutCallShare).HasMaxLength(8);
        builder.Property(e => e.FirstAddedQuarter).HasMaxLength(8);

        builder.Property(e => e.WeightPct).HasPrecision(18, 6);
        builder.Property(e => e.ChangeQoQPct).HasPrecision(18, 6);

        // Primary: list a notable investor's positions in a given quarter
        builder.HasIndex(e => new { e.NotableInvestorId, e.Year, e.Quarter });
        // Secondary: find positions in a security across investors
        builder.HasIndex(e => new { e.Cusip, e.Year, e.Quarter });
        // Per-stock panel query: "who holds AAPL right now"
        builder.HasIndex(e => new { e.StockId, e.Year, e.Quarter });
        // Uniqueness: one snapshot per (investor, quarter, security)
        builder.HasIndex(e => new { e.NotableInvestorId, e.Year, e.Quarter, e.Cusip }).IsUnique();

        builder.HasOne(e => e.Stock)
            .WithMany()
            .HasForeignKey(e => e.StockId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
