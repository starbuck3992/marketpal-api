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

        builder.Property(u => u.DiscordId).HasMaxLength(50);
        builder.Property(u => u.Email).HasMaxLength(254);
        builder.Property(u => u.PasswordHash).HasMaxLength(500);
        builder.Property(u => u.Username).IsRequired().HasMaxLength(100);
        builder.Property(u => u.GlobalName).HasMaxLength(100);
        builder.Property(u => u.Avatar).HasMaxLength(100);
        builder.Property(u => u.EntitlementSource)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(20);

        // NOT NULL + DB default → existing rows backfill to "cs" when the column is added.
        builder.Property(u => u.Language)
            .IsRequired()
            .HasMaxLength(10)
            .HasDefaultValue(UserLanguages.Default);

        // Filtered unique — only enforced when the column is set, so Discord-only
        // and email-only users coexist without clashing on NULLs.
        builder.HasIndex(u => u.DiscordId)
            .IsUnique()
            .HasFilter("\"DiscordId\" IS NOT NULL");

        builder.HasIndex(u => u.Email)
            .IsUnique()
            .HasFilter("\"Email\" IS NOT NULL");

        // Scheduled token-grant job filters on (EntitlementSource != None) and NextTokenGrantAt <= now.
        builder.HasIndex(u => new { u.EntitlementSource, u.NextTokenGrantAt });
    }
}
