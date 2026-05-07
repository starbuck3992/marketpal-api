using MarketPal.Domain.Financials;

namespace MarketPal.Application.Common.Interfaces;

public interface IRevenueProductSegmentationRepository : IRepository<RevenueProductSegmentation>
{
    Task<List<RevenueProductSegmentation>> GetByStockIdAndPeriodsAsync(
        Guid stockId, List<string> periods, CancellationToken ct = default);

    Task<List<RevenueProductSegmentation>> GetByStockIdAsync(
        Guid stockId, int fiscalYearFrom, List<string> periods, CancellationToken ct = default);
}
