using MarketPal.Domain.Billing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MarketPal.Infrastructure.Persistence.Configurations.Billing;

public class SubscriptionConfiguration : IEntityTypeConfiguration<Subscription>
{
    public void Configure(EntityTypeBuilder<Subscription> builder)
    {
        builder.ToTable("subscriptions", "billing");

        builder.HasKey(e => e.Id);

        builder.Property(e => e.Plan)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(e => e.Status)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(e => e.StripeCustomerId).IsRequired().HasMaxLength(100);
        builder.Property(e => e.StripeSubscriptionId).IsRequired().HasMaxLength(100);
        builder.Property(e => e.StripePriceId).IsRequired().HasMaxLength(100);

        // 1:1 with User
        builder.HasIndex(e => e.UserId).IsUnique();

        // Stripe IDs are globally unique — useful for webhook lookups.
        builder.HasIndex(e => e.StripeSubscriptionId).IsUnique();
        builder.HasIndex(e => e.StripeCustomerId).IsUnique();

        builder.HasOne(e => e.User)
            .WithOne()
            .HasForeignKey<Subscription>(e => e.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
