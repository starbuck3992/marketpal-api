using MarketPal.Domain.Market;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MarketPal.Infrastructure.Persistence.Configurations.Market;

public class CompanyProfileConfiguration : IEntityTypeConfiguration<CompanyProfile>
{
    public void Configure(EntityTypeBuilder<CompanyProfile> builder)
    {
        builder.ToTable("company_profiles", "market");

        builder.HasKey(p => p.Id);

        builder.Property(p => p.Ceo)
            .HasMaxLength(200);

        builder.Property(p => p.Website)
            .HasMaxLength(500);
        
        builder.Property(p => p.Description)
            .HasMaxLength(7000);

        builder.Property(p => p.DescriptionCs)
            .HasMaxLength(10000);
    }
}