using MarketPal.Domain.Investors;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MarketPal.Infrastructure.Persistence.Configurations.Investors;

public class FilerSectorConfiguration : IEntityTypeConfiguration<FilerSector>
{
    public void Configure(EntityTypeBuilder<FilerSector> builder)
    {
        builder.ToTable("sectors", "investors");

        builder.HasKey(e => e.Id);

        builder.Property(e => e.IndustryTitle).IsRequired().HasMaxLength(64);

        builder.Property(e => e.Weight).HasPrecision(18, 6);
        builder.Property(e => e.LastWeight).HasPrecision(18, 6);
        builder.Property(e => e.ChangeInWeight).HasPrecision(18, 6);
        builder.Property(e => e.Performance).HasPrecision(18, 6);

        builder.HasIndex(e => new { e.FilerId, e.Year, e.Quarter, e.IndustryTitle }).IsUnique();
    }
}
