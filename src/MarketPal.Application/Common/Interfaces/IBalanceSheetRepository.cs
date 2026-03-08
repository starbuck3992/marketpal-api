using MarketPal.Domain.Financials;

namespace MarketPal.Application.Common.Interfaces;

public interface IBalanceSheetRepository : IRepository<BalanceSheet>
{
    Task<List<BalanceSheet>> GetByStockIdsAndPeriodAsync(
        List<Guid> stockIds, int year, string period, CancellationToken ct = default);
    Task<List<BalanceSheet>> GetByStockIdAsync(Guid stockId, int limit, List<string> periods, CancellationToken ct = default);
}
