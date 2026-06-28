using MarketPal.Domain.Dashboard;

namespace MarketPal.Application.Common.Interfaces;

public interface IDashboardReadRepository : IRepository<DashboardRead>
{
    /// <summary>
    /// The item ids (of the given section) this user has marked read, from the supplied candidate ids.
    /// Used both for the list `IsRead` flag and to skip already-marked ids on insert.
    /// </summary>
    Task<HashSet<Guid>> GetReadItemIdsAsync(
        Guid userId, string itemType, IEnumerable<Guid> itemIds, CancellationToken ct = default);

    /// <summary>
    /// Inserts read markers for the given items, ignoring any already present (idempotent and race-safe
    /// via an upsert — concurrent double-submits can't violate the unique index). Returns the number of
    /// rows actually newly marked.
    /// </summary>
    Task<int> MarkReadAsync(
        Guid userId, string itemType, IReadOnlyList<Guid> itemIds, CancellationToken ct = default);

    /// <summary>Removes read markers for the given items (mark-as-unread). Returns the number removed.</summary>
    Task<int> RemoveReadsAsync(
        Guid userId, string itemType, IEnumerable<Guid> itemIds, CancellationToken ct = default);
}
