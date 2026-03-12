using MarketPal.Domain.News;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MarketPal.Infrastructure.Persistence.Configurations.News;

public class PressReleaseConfiguration : IEntityTypeConfiguration<PressRelease>
{
    public void Configure(EntityTypeBuilder<PressRelease> builder)
    {
        builder.ToTable("press_releases", "news");
        builder.HasKey(e => e.Id);

        builder.HasIndex(e => e.Url).IsUnique();
        builder.HasIndex(e => new { e.StockId, e.PublishedDate });

        builder.Property(e => e.Title).IsRequired().HasMaxLength(500);
        builder.Property(e => e.Url).IsRequired().HasMaxLength(2048);
        builder.Property(e => e.Publisher).IsRequired().HasMaxLength(200);
        builder.Property(e => e.Site).IsRequired().HasMaxLength(200);
        builder.Property(e => e.Text).HasMaxLength(10000);
        builder.Property(e => e.Image).HasMaxLength(2048);

        builder.HasOne(e => e.Stock)
            .WithMany(s => s.PressReleases)
            .HasForeignKey(e => e.StockId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
