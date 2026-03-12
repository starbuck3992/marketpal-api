using MarketPal.Domain.Financials;

namespace MarketPal.Application.Common.Interfaces;

public interface IInsiderTradeRepository : IRepository<InsiderTrade>
{
    Task<HashSet<string>> GetExistingUrlsAsync(IEnumerable<string> urls, CancellationToken ct = default);
    Task<List<InsiderTrade>> GetByStockIdAsync(Guid stockId, int limit, int offset, CancellationToken ct = default);
}
