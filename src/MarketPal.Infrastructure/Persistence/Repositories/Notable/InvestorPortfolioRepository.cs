using MarketPal.Application.Common.Interfaces;
using MarketPal.Domain.Notable;
using Microsoft.EntityFrameworkCore;

namespace MarketPal.Infrastructure.Persistence.Repositories.Notable;

public class InvestorPortfolioRepository : RepositoryBase<InvestorPortfolio>, IInvestorPortfolioRepository
{
    private readonly AppDbContext _context;

    public InvestorPortfolioRepository(AppDbContext context) : base(context)
    {
        _context = context;
    }

    public async Task<List<InvestorPortfolio>> GetByInvestorAndQuarterAsync(
        Guid notableInvestorId, int year, int quarter, CancellationToken ct = default)
    {
        return await _context.InvestorPortfolios
            .Where(p => p.NotableInvestorId == notableInvestorId
                        && p.Year == year
                        && p.Quarter == quarter)
            .ToListAsync(ct);
    }
}
