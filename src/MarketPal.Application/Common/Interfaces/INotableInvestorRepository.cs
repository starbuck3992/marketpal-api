using MarketPal.Domain.Notable;

namespace MarketPal.Application.Common.Interfaces;

public interface INotableInvestorRepository : IRepository<NotableInvestor>
{
    // Returns TRACKED entities so callers can mutate fields and SaveChanges picks them up.
    // Safe to load all at once — the curated list is tiny (~30 rows).
    Task<Dictionary<string, NotableInvestor>> GetByCiksAsync(
        IReadOnlyCollection<string> ciks, CancellationToken ct = default);

    // Returns NO-TRACKING entities. Callers that need to mutate a row should reload via GetByIdAsync.
    Task<List<NotableInvestor>> GetActiveAsync(CancellationToken ct = default);

    // NO-TRACKING. Active+public investors with Performance loaded for the list view.
    Task<List<NotableInvestor>> GetActiveListWithPerformanceAsync(CancellationToken ct = default);

    // NO-TRACKING. Includes Performance.
    Task<NotableInvestor?> GetBySlugWithPerformanceAsync(string slug, CancellationToken ct = default);
}
