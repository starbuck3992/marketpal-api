using MarketPal.Domain.Auth;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MarketPal.Infrastructure.Persistence.Configurations.Auth;

public class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("users", "auth");
        builder.HasKey(u => u.Id);

        builder.Property(u => u.DiscordId).IsRequired().HasMaxLength(50);
        builder.Property(u => u.Username).IsRequired().HasMaxLength(100);
        builder.Property(u => u.GlobalName).HasMaxLength(100);
        builder.Property(u => u.Avatar).HasMaxLength(100);
        builder.Property(u => u.EntitlementSource)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.HasIndex(u => u.DiscordId).IsUnique();

        // Scheduled token-grant job filters on (EntitlementSource != None) and NextTokenGrantAt <= now.
        builder.HasIndex(u => new { u.EntitlementSource, u.NextTokenGrantAt });
    }
}
