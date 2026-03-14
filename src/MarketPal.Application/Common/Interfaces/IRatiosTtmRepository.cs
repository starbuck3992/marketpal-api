using MarketPal.Domain.Financials;

namespace MarketPal.Application.Common.Interfaces;

public interface IRatiosTtmRepository : IRepository<RatiosTtm>
{
    Task<List<RatiosTtm>> GetByStockIdsAsync(List<Guid> stockIds, CancellationToken ct = default);
}
