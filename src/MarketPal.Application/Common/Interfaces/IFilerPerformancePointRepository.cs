using MarketPal.Domain.Investors;

namespace MarketPal.Application.Common.Interfaces;

public interface IFilerPerformancePointRepository : IRepository<FilerPerformancePoint>
{
    Task<List<FilerPerformancePoint>> GetByFilerIdAsync(Guid filerId, CancellationToken ct = default);

    /// <summary>All points of active tracked filers (featured + previously-featured) — the aggregate series universe.</summary>
    Task<List<FilerPerformancePoint>> GetForAggregateFilersAsync(CancellationToken ct = default);

    /// <summary>
    /// Earliest and latest reported quarter (as year*4+quarter indices) per filer — one
    /// batched query. Powers the true track-record length; performance_points holds the
    /// FULL history (unlike holdings, which are truncated to the synced window).
    /// </summary>
    Task<Dictionary<Guid, (int MinIndex, int MaxIndex)>> GetQuarterRangeByFilerIdsAsync(
        IReadOnlyCollection<Guid> filerIds, CancellationToken ct = default);
}
