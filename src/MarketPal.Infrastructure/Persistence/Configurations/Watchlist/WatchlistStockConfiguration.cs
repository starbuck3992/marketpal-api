using MarketPal.Domain.Watchlist;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MarketPal.Infrastructure.Persistence.Configurations.Watchlist;

public class WatchlistStockConfiguration : IEntityTypeConfiguration<WatchlistStock>
{
    public void Configure(EntityTypeBuilder<WatchlistStock> builder)
    {
        builder.ToTable("watchlist_stocks", "watchlist");

        builder.HasKey(e => e.Id);

        // A stock appears at most once per watchlist
        builder.HasIndex(e => new { e.WatchlistId, e.StockId }).IsUnique();

        builder.HasOne(e => e.Watchlist)
            .WithMany(w => w.WatchlistStocks)
            .HasForeignKey(e => e.WatchlistId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(e => e.Stock)
            .WithMany()
            .HasForeignKey(e => e.StockId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
