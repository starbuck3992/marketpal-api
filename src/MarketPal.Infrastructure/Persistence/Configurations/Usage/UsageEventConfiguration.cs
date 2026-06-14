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

        // Holds the request route template written by UsageLoggingMiddleware,
        // e.g. "GET /stocks/{ticker}/revenue-geographic-segmentation" — wider than a short
        // semantic name so long route templates fit.
        builder.Property(e => e.UsageType)
            .IsRequired()
            .HasMaxLength(200);

        // "What did user X do recently?"
        builder.HasIndex(e => new { e.UserId, e.CreatedAt });

        // "How often is endpoint Z called, over time?" — UsageType leads as the most selective filter.
        builder.HasIndex(e => new { e.UsageType, e.TargetId, e.CreatedAt });
    }
}
