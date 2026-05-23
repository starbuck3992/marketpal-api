using MarketPal.Domain.Financials;

namespace MarketPal.Application.Common.Interfaces;

public interface IBalanceSheetRepository : IRepository<BalanceSheet>
{
    Task<List<BalanceSheet>> GetByStockIdsAndPeriodsAsync(
        List<Guid> stockIds, int year, List<string> periods, CancellationToken ct = default);

    Task<Dictionary<(Guid StockId, int FiscalYear, string Period), (Guid Id, DateTime CreatedAt, string? Hash)>>
        GetExistingKeysWithHashAsync(List<Guid> stockIds, int year, List<string> periods, CancellationToken ct = default);

    Task<List<BalanceSheet>> GetByStockIdAsync(Guid stockId, int fiscalYearFrom, List<string> periods, CancellationToken ct = default);
}
