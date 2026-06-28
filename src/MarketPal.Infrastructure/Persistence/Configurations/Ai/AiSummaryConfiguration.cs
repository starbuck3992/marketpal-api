using MarketPal.Domain.Ai;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MarketPal.Infrastructure.Persistence.Configurations.Ai;

public class AiSummaryConfiguration : IEntityTypeConfiguration<AiSummary>
{
    public void Configure(EntityTypeBuilder<AiSummary> builder)
    {
        builder.ToTable("ai_summaries", "ai");

        builder.HasKey(e => e.Id);

        builder.Property(e => e.SummaryType).IsRequired().HasMaxLength(30);
        builder.Property(e => e.TargetKey).IsRequired().HasMaxLength(100);

        // jsonb so the per-type payload can be queried/indexed later if needed.
        builder.Property(e => e.Content).IsRequired().HasColumnType("jsonb");

        // Czech translation, lazily filled on first Czech-language request (nullable).
        builder.Property(e => e.ContentCs).HasColumnType("jsonb");

        // One shared summary per (type, event).
        builder.HasIndex(e => new { e.SummaryType, e.TargetKey }).IsUnique();
    }
}
