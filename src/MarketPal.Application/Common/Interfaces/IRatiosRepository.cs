using MarketPal.Domain.Financials;

namespace MarketPal.Application.Common.Interfaces;

public interface IRatiosRepository : IRepository<Ratios>
{
    Task<List<Ratios>> GetByStockIdAsync(Guid stockId, List<string> periods, int fiscalYearFrom, CancellationToken ct = default);
    Task<int> CountByStockIdAsync(Guid stockId, CancellationToken ct = default);
    Task<HashSet<(Guid StockId, int FiscalYear, string Period)>> GetExistingKeysAsync(Guid stockId, CancellationToken ct = default);
}
