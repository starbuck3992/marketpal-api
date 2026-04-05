using MarketPal.Domain.Financials;

namespace MarketPal.Application.Common.Interfaces;

public interface IIncomeStatementRepository : IRepository<IncomeStatement>
{
    Task<List<IncomeStatement>> GetByStockIdsAndPeriodsAsync(List<Guid> stockIds, int year, List<string> periods, CancellationToken ct = default);
    Task<HashSet<(Guid StockId, int FiscalYear, string Period)>> GetExistingKeysAsync(List<Guid> stockIds, int year, List<string> periods, CancellationToken ct = default);
    Task<List<IncomeStatement>> GetByStockIdAsync(Guid stockId, int limit, List<string> periods, CancellationToken ct = default);
}