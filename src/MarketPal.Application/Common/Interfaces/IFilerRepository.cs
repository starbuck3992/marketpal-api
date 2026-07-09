using MarketPal.Domain.Investors;

namespace MarketPal.Application.Common.Interfaces;

public interface IFilerRepository : IRepository<Filer>
{
    Task<Dictionary<string, Guid>> GetCikIdMapAsync(
        IReadOnlyCollection<string> ciks, CancellationToken ct = default);

    Task<Dictionary<string, Filer>> GetTrackedByCiksAsync(
        IReadOnlyCollection<string> ciks, CancellationToken ct = default);

    /// <summary>Cik → filer Name for ALL filers (not just tracked) — backfills holder
    /// rows FMP returns with a blank investorName (e.g. Vanguard) from the filer list.</summary>
    Task<Dictionary<string, string>> GetNamesByCiksAsync(
        IReadOnlyCollection<string> ciks, CancellationToken ct = default);

    Task<Filer?> GetTrackedByCikAsync(string cik, CancellationToken ct = default);

    Task<Dictionary<string, Guid>> GetActiveCikIdMapAsync(CancellationToken ct = default);

    /// <summary>Cik → Id for the curated set only (active + featured).</summary>
    Task<Dictionary<string, Guid>> GetFeaturedCikIdMapAsync(CancellationToken ct = default);

    Task<List<string>> GetAllSlugsAsync(CancellationToken ct = default);

    Task<Filer?> GetBySlugWithPerformanceAsync(string slug, CancellationToken ct = default);

    Task<(List<Filer> Items, int Total)> GetListAsync(
        bool featuredOnly,
        bool trackedOnly,
        Gridify.GridifyQuery query,
        Gridify.IGridifyMapper<Filer> mapper,
        CancellationToken ct = default);
}
