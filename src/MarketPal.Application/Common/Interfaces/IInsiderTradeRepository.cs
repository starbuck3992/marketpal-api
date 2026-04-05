using MarketPal.Domain.Financials;

namespace MarketPal.Application.Common.Interfaces;

public interface IInsiderTradeRepository : IRepository<InsiderTrade>
{
    Task<HashSet<string>> GetExistingUrlsAsync(IEnumerable<string> urls, CancellationToken ct = default);
    Task<HashSet<(string Url, decimal SecuritiesTransacted, DateTime TransactionDate, string? SecurityName)>>
        GetExistingCompositeKeysAsync(Guid stockId, IEnumerable<string> urls, CancellationToken ct = default);
    Task<int> CountByStockIdAsync(Guid stockId, CancellationToken ct = default);
    Task<List<InsiderTrade>> GetByStockIdAsync(Guid stockId, DateTime from, DateTime to, CancellationToken ct = default);
}
