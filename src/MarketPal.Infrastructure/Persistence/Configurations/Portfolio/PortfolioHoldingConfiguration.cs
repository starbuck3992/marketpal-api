using MarketPal.Domain.Portfolio;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MarketPal.Infrastructure.Persistence.Configurations.Portfolio;

public class PortfolioHoldingConfiguration : IEntityTypeConfiguration<PortfolioHolding>
{
    public void Configure(EntityTypeBuilder<PortfolioHolding> builder)
    {
        builder.ToTable("portfolio_holdings", "portfolio");

        builder.HasKey(e => e.Id);

        // One row per stock per user — a user can't hold the same stock twice.
        builder.HasIndex(e => new { e.UserId, e.StockId }).IsUnique();

        builder.HasOne(e => e.Stock)
            .WithMany()
            .HasForeignKey(e => e.StockId)
            .OnDelete(DeleteBehavior.Cascade);

        // UserId FK to auth.users (cascade so holdings vanish with the user).
        builder.HasOne<MarketPal.Domain.Auth.User>()
            .WithMany()
            .HasForeignKey(e => e.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
