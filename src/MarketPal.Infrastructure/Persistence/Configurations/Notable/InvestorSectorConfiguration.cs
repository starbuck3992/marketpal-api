using MarketPal.Domain.Notable;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MarketPal.Infrastructure.Persistence.Configurations.Notable;

public class InvestorSectorConfiguration : IEntityTypeConfiguration<InvestorSector>
{
    public void Configure(EntityTypeBuilder<InvestorSector> builder)
    {
        builder.ToTable("investor_sectors", "notable");

        builder.HasKey(e => e.Id);

        builder.Property(e => e.IndustryTitle).IsRequired().HasMaxLength(64);
        builder.Property(e => e.IndustryTitleCs).HasMaxLength(64);

        builder.Property(e => e.Weight).HasPrecision(18, 6);
        builder.Property(e => e.LastWeight).HasPrecision(18, 6);
        builder.Property(e => e.ChangeInWeight).HasPrecision(18, 6);
        builder.Property(e => e.Performance).HasPrecision(18, 6);

        builder.HasIndex(e => new { e.NotableInvestorId, e.Year, e.Quarter });
        builder.HasIndex(e => new { e.NotableInvestorId, e.Year, e.Quarter, e.IndustryTitle }).IsUnique();
    }
}
