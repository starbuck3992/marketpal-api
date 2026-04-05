using MarketPal.Domain.Financials;

namespace MarketPal.Application.Common.Interfaces;

public interface ICashFlowStatementRepository : IRepository<CashFlowStatement>
{
    Task<List<CashFlowStatement>> GetByStockIdsAndPeriodsAsync(
        List<Guid> stockIds, int year, List<string> periods, CancellationToken ct = default);
    Task<HashSet<(Guid StockId, int FiscalYear, string Period)>> GetExistingKeysAsync(List<Guid> stockIds, int year, List<string> periods, CancellationToken ct = default);
    Task<List<CashFlowStatement>> GetByStockIdAsync(Guid stockId, int limit, List<string> periods, CancellationToken ct = default);
}
