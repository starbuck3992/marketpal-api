using MarketPal.Domain.Investors;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MarketPal.Infrastructure.Persistence.Configurations.Investors;

public class FilerFilingConfiguration : IEntityTypeConfiguration<FilerFiling>
{
    public void Configure(EntityTypeBuilder<FilerFiling> builder)
    {
        builder.ToTable("filings", "investors");

        builder.HasKey(e => e.Id);

        builder.Property(e => e.FormType).IsRequired().HasMaxLength(16);

        builder.HasIndex(e => new { e.FilerId, e.Year, e.Quarter }).IsUnique();
        // Highlights read "most recently filed first".
        builder.HasIndex(e => e.FilingDate);

        builder.HasOne(e => e.Filer)
            .WithMany()
            .HasForeignKey(e => e.FilerId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
