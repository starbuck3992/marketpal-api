using MarketPal.Domain.Reports;

namespace MarketPal.Application.Common.Interfaces;

public interface IReportRepository : IRepository<Report>
{
    Task<Report?> GetByIdForUserAsync(Guid reportId, Guid userId, CancellationToken ct = default);

    Task<Report?> FindAsync(
        Guid userId, Guid? watchlistId, string type, DateOnly periodStart, CancellationToken ct = default);

    Task<List<Report>> GetByWatchlistIdForUserAsync(
        Guid watchlistId, Guid userId, CancellationToken ct = default);
}
