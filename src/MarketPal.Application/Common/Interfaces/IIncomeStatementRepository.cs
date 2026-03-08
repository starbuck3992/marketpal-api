using MarketPal.Domain.Financials;

namespace MarketPal.Application.Common.Interfaces;

public interface IIncomeStatementRepository : IRepository<IncomeStatement>
{
    Task<List<IncomeStatement>> GetByStockIdsAndPeriodAsync(List<Guid> stockIds, int year, string period, CancellationToken ct = default);
    Task<List<IncomeStatement>> GetByStockIdAsync(Guid stockId, int limit, List<string> periods, CancellationToken ct = default);
}