using MarketPal.Domain.Investors;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MarketPal.Infrastructure.Persistence.Configurations.Investors;

public class PersonConfiguration : IEntityTypeConfiguration<Person>
{
    public void Configure(EntityTypeBuilder<Person> builder)
    {
        builder.ToTable("persons", "investors");

        builder.HasKey(e => e.Id);

        builder.Property(e => e.Slug).IsRequired().HasMaxLength(80);
        builder.Property(e => e.Name).IsRequired().HasMaxLength(128);
        builder.Property(e => e.Role).HasMaxLength(64);
        builder.Property(e => e.Style).HasMaxLength(32);
        builder.Property(e => e.StyleLabel).HasMaxLength(64);
        builder.Property(e => e.Bio).HasMaxLength(2000);
        builder.Property(e => e.BioCs).HasMaxLength(2000);
        builder.Property(e => e.PhotoUrl).HasMaxLength(512);
        builder.Property(e => e.PhotoAttribution).HasMaxLength(512);

        builder.HasIndex(e => e.Slug).IsUnique();
        builder.HasIndex(e => e.PrimaryFilerId);

        builder.HasOne(e => e.PrimaryFiler)
            .WithMany(f => f.Persons)
            .HasForeignKey(e => e.PrimaryFilerId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
