using MarketPal.Domain.Investors;

namespace MarketPal.Application.Common.Interfaces;

public interface IFilerFilingRepository : IRepository<FilerFiling>
{
    /// <summary>All stored filings for the given filers — the candidate set is ~30 curated filers, so this stays small.</summary>
    Task<List<FilerFiling>> GetByFilerIdsAsync(IReadOnlyCollection<Guid> filerIds, CancellationToken ct = default);

    /// <summary>All stored filings for one filer — for the sync's per-quarter upsert.</summary>
    Task<List<FilerFiling>> GetByFilerIdAsync(Guid filerId, CancellationToken ct = default);

    /// <summary>Most recently filed first (filings of active + featured filers only), with Filer loaded.</summary>
    Task<List<FilerFiling>> GetRecentAsync(int limit, CancellationToken ct = default);
}
