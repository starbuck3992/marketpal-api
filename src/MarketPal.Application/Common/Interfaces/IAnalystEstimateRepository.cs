using MarketPal.Domain.Financials;

namespace MarketPal.Application.Common.Interfaces;

public interface IAnalystEstimateRepository : IRepository<AnalystEstimate>
{
    Task<List<AnalystEstimate>> GetByStockIdAndPeriodsAsync(
        Guid stockId, List<string> periods, CancellationToken ct = default);

    Task<List<AnalystEstimate>> GetByStockIdAsync(
        Guid stockId, int fiscalYearFrom, List<string> periods, CancellationToken ct = default);
}
