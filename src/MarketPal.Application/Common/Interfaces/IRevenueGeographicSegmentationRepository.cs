using MarketPal.Domain.Financials;

namespace MarketPal.Application.Common.Interfaces;

public interface IRevenueGeographicSegmentationRepository : IRepository<RevenueGeographicSegmentation>
{
    Task<List<RevenueGeographicSegmentation>> GetByStockIdAndPeriodsAsync(
        Guid stockId, List<string> periods, CancellationToken ct = default);

    Task<List<RevenueGeographicSegmentation>> GetByStockIdAsync(
        Guid stockId, int limit, List<string> periods, CancellationToken ct = default);
}
