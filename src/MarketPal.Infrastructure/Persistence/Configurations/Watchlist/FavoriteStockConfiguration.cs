using MarketPal.Domain.Watchlist;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MarketPal.Infrastructure.Persistence.Configurations.Watchlist;

public class FavoriteStockConfiguration : IEntityTypeConfiguration<FavoriteStock>
{
    public void Configure(EntityTypeBuilder<FavoriteStock> builder)
    {
        builder.ToTable("favorite_stocks", "watchlist");

        builder.HasKey(e => e.Id);

        // One favorite per user/stock pair
        builder.HasIndex(e => new { e.UserId, e.StockId }).IsUnique();

        builder.HasOne(e => e.User)
            .WithMany()
            .HasForeignKey(e => e.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(e => e.Stock)
            .WithMany()
            .HasForeignKey(e => e.StockId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
