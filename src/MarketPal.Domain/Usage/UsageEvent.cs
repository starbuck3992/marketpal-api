using MarketPal.Domain.Common;

namespace MarketPal.Domain.Usage;

/// <summary>
/// Append-only usage/audit log row. No FKs — loose coupling so we can keep
/// history when users or target entities are deleted.
/// </summary>
public class UsageEvent : BaseEntity
{
    public Guid? UserId { get; set; }
    public required string UsageType { get; set; }
    public Guid? TargetId { get; set; }
}
