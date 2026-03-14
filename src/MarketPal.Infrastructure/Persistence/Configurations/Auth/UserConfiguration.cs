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
        builder.Property(u => u.Tier).IsRequired().HasMaxLength(50);

        builder.HasIndex(u => u.DiscordId).IsUnique();
    }
}
