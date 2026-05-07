using MarketPal.Domain.News;

namespace MarketPal.Application.Common.Interfaces;

public interface IPressReleaseRepository : IRepository<PressRelease>
{
    Task<HashSet<string>> GetExistingUrlsAsync(IEnumerable<string> urls, CancellationToken ct = default);
    Task<int> CountByStockIdAsync(Guid stockId, CancellationToken ct = default);
    Task<List<PressRelease>> GetByStockIdAsync(Guid stockId, int limit, int offset, CancellationToken ct = default);
    Task<List<PressRelease>> GetByStockIdAsync(Guid stockId, DateTime dateFrom, DateTime dateTo, CancellationToken ct = default);
}
