using MarketPal.Domain.Investors;

namespace MarketPal.Application.Common.Interfaces;

public interface IFilerRepository : IRepository<Filer>
{
    Task<Dictionary<string, Guid>> GetCikIdMapAsync(
        IReadOnlyCollection<string> ciks, CancellationToken ct = default);

    Task<Dictionary<string, Filer>> GetTrackedByCiksAsync(
        IReadOnlyCollection<string> ciks, CancellationToken ct = default);

    Task<Filer?> GetTrackedByCikAsync(string cik, CancellationToken ct = default);

    Task<Dictionary<string, Guid>> GetActiveCikIdMapAsync(CancellationToken ct = default);

    Task<List<string>> GetAllSlugsAsync(CancellationToken ct = default);
}
