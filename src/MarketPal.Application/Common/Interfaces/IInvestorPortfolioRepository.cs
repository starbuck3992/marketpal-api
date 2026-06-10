using MarketPal.Domain.Notable;

namespace MarketPal.Application.Common.Interfaces;

public interface IInvestorPortfolioRepository : IRepository<InvestorPortfolio>
{
    // Returns TRACKED entities so callers can mutate fields and SaveChanges picks them up.
    Task<List<InvestorPortfolio>> GetByInvestorAndQuarterAsync(
        Guid notableInvestorId, int year, int quarter, CancellationToken ct = default);
}
