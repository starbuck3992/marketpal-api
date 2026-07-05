using MarketPal.Domain.Investors;

namespace MarketPal.Application.Common.Interfaces;

public interface IPersonRepository : IRepository<Person>
{
    Task<Dictionary<string, Person>> GetTrackedBySlugsAsync(
        IReadOnlyCollection<string> slugs, CancellationToken ct = default);

    Task<Person?> GetBySlugWithPrimaryFilerAsync(string slug, CancellationToken ct = default);

    Task<List<Person>> GetByPrimaryFilerIdAsync(Guid filerId, CancellationToken ct = default);

    Task<ILookup<Guid, Person>> GetByPrimaryFilerIdsAsync(
        IReadOnlyCollection<Guid> filerIds, CancellationToken ct = default);

    /// <summary>All persons (the table is seed-owned, ~60 rows) — for seed reconciliation and photo enrichment.</summary>
    Task<List<Person>> GetAllAsync(CancellationToken ct = default);

    void Remove(Person person);
}
