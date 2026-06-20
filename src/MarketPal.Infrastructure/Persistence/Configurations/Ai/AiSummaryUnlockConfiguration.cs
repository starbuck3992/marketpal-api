using MarketPal.Domain.Ai;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MarketPal.Infrastructure.Persistence.Configurations.Ai;

public class AiSummaryUnlockConfiguration : IEntityTypeConfiguration<AiSummaryUnlock>
{
    public void Configure(EntityTypeBuilder<AiSummaryUnlock> builder)
    {
        builder.ToTable("ai_summary_unlocks", "ai");

        builder.HasKey(e => e.Id);

        // A user unlocks a given summary at most once.
        builder.HasIndex(e => new { e.UserId, e.AiSummaryId }).IsUnique();

        builder.HasOne(e => e.AiSummary)
            .WithMany()
            .HasForeignKey(e => e.AiSummaryId)
            .OnDelete(DeleteBehavior.Cascade);

        // UserId FK to auth.users (cascade so unlocks vanish with the user).
        builder.HasOne<MarketPal.Domain.Auth.User>()
            .WithMany()
            .HasForeignKey(e => e.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
