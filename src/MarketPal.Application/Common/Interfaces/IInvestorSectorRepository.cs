using MarketPal.Domain.Notable;

namespace MarketPal.Application.Common.Interfaces;

public interface IInvestorSectorRepository : IRepository<InvestorSector>
{
    // Returns TRACKED entities so callers can mutate fields and SaveChanges picks them up.
    Task<List<InvestorSector>> GetByInvestorAndQuarterAsync(
        Guid notableInvestorId, int year, int quarter, CancellationToken ct = default);
}
