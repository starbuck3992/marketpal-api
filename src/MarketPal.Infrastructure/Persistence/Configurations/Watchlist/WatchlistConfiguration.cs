using MarketPal.Domain.Watchlist;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MarketPal.Infrastructure.Persistence.Configurations.Watchlist;

public class WatchlistConfiguration : IEntityTypeConfiguration<Domain.Watchlist.Watchlist>
{
    public void Configure(EntityTypeBuilder<Domain.Watchlist.Watchlist> builder)
    {
        builder.ToTable("watchlists", "watchlist");

        builder.HasKey(e => e.Id);

        // One user cannot have two watchlists with the same name
        builder.HasIndex(e => new { e.UserId, e.Name }).IsUnique();

        builder.Property(e => e.Name).IsRequired().HasMaxLength(50);

        builder.Property(e => e.AutoGenerateReport)
            .IsRequired()
            .HasDefaultValue(false);

        builder.HasOne(e => e.User)
            .WithMany()
            .HasForeignKey(e => e.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(e => e.WatchlistStocks)
            .WithOne(ws => ws.Watchlist)
            .HasForeignKey(ws => ws.WatchlistId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
