using MarketPal.Domain.Investors;

namespace MarketPal.Application.Common.Interfaces;

public interface IPersonRepository : IRepository<Person>
{
    Task<Dictionary<string, Person>> GetTrackedBySlugsAsync(
        IReadOnlyCollection<string> slugs, CancellationToken ct = default);
}
