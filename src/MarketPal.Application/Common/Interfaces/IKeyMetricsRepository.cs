using MarketPal.Domain.Financials;

namespace MarketPal.Application.Common.Interfaces;

public interface IKeyMetricsRepository : IRepository<KeyMetrics>
{
    Task<List<KeyMetrics>> GetByStockIdAsync(Guid stockId, List<string> periods, int fiscalYearFrom, CancellationToken ct = default);
    Task<int> CountByStockIdAsync(Guid stockId, CancellationToken ct = default);
    Task<HashSet<(Guid StockId, int FiscalYear, string Period)>> GetExistingKeysAsync(Guid stockId, CancellationToken ct = default);
}
