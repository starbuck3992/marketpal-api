using MarketPal.Domain.Common;

namespace MarketPal.Domain.Ai;

/// <summary>
/// Records that a user has unlocked (paid tokens for, or generated) a given <see cref="AiSummary"/>.
/// One row per (UserId, AiSummaryId); its presence makes future views free for that user.
/// </summary>
public class AiSummaryUnlock : BaseEntity
{
    public Guid UserId { get; set; }
    public Guid AiSummaryId { get; set; }

    // Navigation
    public AiSummary AiSummary { get; set; } = null!;
}
