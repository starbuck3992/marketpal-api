using MarketPal.Domain.Investors;

namespace MarketPal.Application.Common.Interfaces;

public interface IFilerPerformancePointRepository : IRepository<FilerPerformancePoint>
{
    Task<List<FilerPerformancePoint>> GetByFilerIdAsync(Guid filerId, CancellationToken ct = default);

    /// <summary>All points of active + featured filers — one batched query for the aggregate series.</summary>
    Task<List<FilerPerformancePoint>> GetForFeaturedFilersAsync(CancellationToken ct = default);
}
