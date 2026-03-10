using MarketPal.Domain.Financials;

namespace MarketPal.Application.Common.Interfaces;

public interface IKeyMetricsTtmRepository : IRepository<KeyMetricsTtm>
{
    Task<List<KeyMetricsTtm>> GetByStockIdsAsync(List<Guid> stockIds, CancellationToken ct = default);
}