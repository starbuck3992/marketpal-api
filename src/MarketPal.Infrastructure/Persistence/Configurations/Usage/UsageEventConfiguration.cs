using MarketPal.Domain.Usage;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MarketPal.Infrastructure.Persistence.Configurations.Usage;

public class UsageEventConfiguration : IEntityTypeConfiguration<UsageEvent>
{
    public void Configure(EntityTypeBuilder<UsageEvent> builder)
    {
        builder.ToTable("usage_events", "usage");

        builder.HasKey(e => e.Id);

        builder.Property(e => e.UsageType)
            .IsRequired()
            .HasMaxLength(50);

        // "What did user X do recently?"
        builder.HasIndex(e => new { e.UserId, e.CreatedAt });

        // "When was target Y last touched / how often?" — UsageType leads because it's the most selective filter
        // when querying e.g. all GetStockById hits for a stock.
        builder.HasIndex(e => new { e.UsageType, e.TargetId, e.CreatedAt });
    }
}
