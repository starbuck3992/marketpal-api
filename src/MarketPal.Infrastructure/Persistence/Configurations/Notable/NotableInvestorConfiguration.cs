using MarketPal.Domain.Notable;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MarketPal.Infrastructure.Persistence.Configurations.Notable;

public class NotableInvestorConfiguration : IEntityTypeConfiguration<NotableInvestor>
{
    public void Configure(EntityTypeBuilder<NotableInvestor> builder)
    {
        builder.ToTable("notable_investors", "notable");

        builder.HasKey(e => e.Id);

        builder.Property(e => e.Cik).IsRequired().HasMaxLength(10);
        builder.Property(e => e.Slug).IsRequired().HasMaxLength(64);
        builder.Property(e => e.Name).IsRequired().HasMaxLength(128);
        builder.Property(e => e.FundName).IsRequired().HasMaxLength(128);
        builder.Property(e => e.Style).IsRequired().HasMaxLength(32);
        builder.Property(e => e.StyleLabel).HasMaxLength(64);
        builder.Property(e => e.Bio).HasMaxLength(2000);
        builder.Property(e => e.BioCs).HasMaxLength(2000);
        builder.Property(e => e.AvatarColor).HasMaxLength(10);

        builder.Property(e => e.IsActive).IsRequired().HasDefaultValue(true);
        builder.Property(e => e.IsPublic).IsRequired().HasDefaultValue(true);

        builder.HasIndex(e => e.Cik).IsUnique();
        builder.HasIndex(e => e.Slug).IsUnique();
        builder.HasIndex(e => e.IsActive);
        builder.HasIndex(e => e.IsPublic);
        builder.HasIndex(e => e.Style);

        builder.HasOne(e => e.Performance)
            .WithOne(p => p.NotableInvestor)
            .HasForeignKey<InvestorPerformance>(p => p.NotableInvestorId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(e => e.Portfolios)
            .WithOne(p => p.NotableInvestor)
            .HasForeignKey(p => p.NotableInvestorId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(e => e.Sectors)
            .WithOne(s => s.NotableInvestor)
            .HasForeignKey(s => s.NotableInvestorId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
