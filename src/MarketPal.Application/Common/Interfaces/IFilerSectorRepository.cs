using MarketPal.Domain.Investors;

namespace MarketPal.Application.Common.Interfaces;

public interface IFilerSectorRepository : IRepository<FilerSector>
{
    Task<Dictionary<string, (Guid Id, DateTime CreatedAt)>> GetExistingKeyMapAsync(
        Guid filerId, int year, int quarter, CancellationToken ct = default);

    Task<List<FilerSector>> GetByFilerAndQuarterAsync(
        Guid filerId, int year, int quarter, CancellationToken ct = default);
}
