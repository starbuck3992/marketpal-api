using MarketPal.Domain.Financials;

namespace MarketPal.Application.Common.Interfaces;

public interface IRatiosTtmRepository : IRepository<RatiosTtm>
{
    Task<RatiosTtm?> GetByStockIdAsync(Guid stockId, CancellationToken ct = default);
    Task<List<RatiosTtm>> GetByStockIdsAsync(List<Guid> stockIds, CancellationToken ct = default);
}
