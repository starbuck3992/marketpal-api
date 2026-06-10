using MarketPal.Domain.Notable;

namespace MarketPal.Application.Common.Interfaces;

public interface IInvestorPerformanceRepository : IRepository<InvestorPerformance>
{
    // Returns the TRACKED entity (or null) so callers can mutate fields and SaveChanges picks them up.
    Task<InvestorPerformance?> GetByInvestorIdAsync(
        Guid notableInvestorId, CancellationToken ct = default);
}
