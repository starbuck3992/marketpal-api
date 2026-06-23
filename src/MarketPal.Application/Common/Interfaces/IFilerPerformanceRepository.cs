using MarketPal.Domain.Investors;

namespace MarketPal.Application.Common.Interfaces;

public interface IFilerPerformanceRepository : IRepository<FilerPerformance>
{
    Task<FilerPerformance?> GetTrackedByFilerIdAsync(
        Guid filerId, CancellationToken ct = default);
}
