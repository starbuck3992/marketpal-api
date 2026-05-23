using MarketPal.Domain.Financials;

namespace MarketPal.Application.Common.Interfaces;

public interface IIncomeStatementRepository : IRepository<IncomeStatement>
{
    Task<List<IncomeStatement>> GetByStockIdsAndPeriodsAsync(
        List<Guid> stockIds, int year, List<string> periods, CancellationToken ct = default);

    Task<Dictionary<(Guid StockId, int FiscalYear, string Period), (Guid Id, DateTime CreatedAt, string? Hash)>>
        GetExistingKeysWithHashAsync(List<Guid> stockIds, int year, List<string> periods, CancellationToken ct = default);

    Task<List<IncomeStatement>> GetByStockIdAsync(Guid stockId, int fiscalYearFrom, List<string> periods, CancellationToken ct = default);
}
