using MarketPal.Domain.Investors;

namespace MarketPal.Application.Common.Interfaces;

public interface IFilerPerformanceRepository : IRepository<FilerPerformance>
{
    Task<FilerPerformance?> GetTrackedByFilerIdAsync(
        Guid filerId, CancellationToken ct = default);

    Task<FilerPerformance?> GetByFilerIdAsync(
        Guid filerId, CancellationToken ct = default);

    /// <summary>Performance rows of all active tracked filers (featured + previously-featured) — for the beat-the-index stats.</summary>
    Task<List<FilerPerformance>> GetForAggregateFilersAsync(CancellationToken ct = default);
}
