using MarketPal.Domain.Investors;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MarketPal.Infrastructure.Persistence.Configurations.Investors;

public class FilerConfiguration : IEntityTypeConfiguration<Filer>
{
    public void Configure(EntityTypeBuilder<Filer> builder)
    {
        builder.ToTable("filers", "investors");

        builder.HasKey(e => e.Id);

        builder.Property(e => e.Cik).IsRequired().HasMaxLength(10);
        builder.Property(e => e.Slug).IsRequired().HasMaxLength(80);
        builder.Property(e => e.Name).IsRequired().HasMaxLength(160);
        builder.Property(e => e.SicCode).HasMaxLength(8);
        builder.Property(e => e.WebsiteUrl).HasMaxLength(256);
        builder.Property(e => e.LastQuarter).HasMaxLength(8);
        builder.Property(e => e.LatestSyncStatus).HasMaxLength(16);

        builder.Property(e => e.IsFeatured).IsRequired().HasDefaultValue(false);
        builder.Property(e => e.IsActive).IsRequired().HasDefaultValue(true);

        builder.Property(e => e.AssetsUnderManagement).HasPrecision(24, 2);

        builder.HasIndex(e => e.Cik).IsUnique();
        builder.HasIndex(e => e.Slug).IsUnique();
        builder.HasIndex(e => e.AssetsUnderManagement)
            .IsDescending();

        builder.HasOne(e => e.Performance)
            .WithOne(p => p.Filer)
            .HasForeignKey<FilerPerformance>(p => p.FilerId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(e => e.Holdings)
            .WithOne(h => h.Filer)
            .HasForeignKey(h => h.FilerId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(e => e.Sectors)
            .WithOne(s => s.Filer)
            .HasForeignKey(s => s.FilerId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
