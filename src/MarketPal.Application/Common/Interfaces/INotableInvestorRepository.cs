using MarketPal.Domain.Notable;

namespace MarketPal.Application.Common.Interfaces;

public interface INotableInvestorRepository : IRepository<NotableInvestor>
{
    // Returns TRACKED entities so callers can mutate fields and SaveChanges picks them up.
    // Safe to load all at once — the curated list is tiny (~30 rows).
    Task<Dictionary<string, NotableInvestor>> GetByCiksAsync(
        IReadOnlyCollection<string> ciks, CancellationToken ct = default);
}
