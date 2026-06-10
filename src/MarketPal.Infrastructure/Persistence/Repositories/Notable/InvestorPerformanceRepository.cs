using MarketPal.Application.Common.Interfaces;
using MarketPal.Domain.Notable;
using Microsoft.EntityFrameworkCore;

namespace MarketPal.Infrastructure.Persistence.Repositories.Notable;

public class InvestorPerformanceRepository : RepositoryBase<InvestorPerformance>, IInvestorPerformanceRepository
{
    private readonly AppDbContext _context;

    public InvestorPerformanceRepository(AppDbContext context) : base(context)
    {
        _context = context;
    }

    public async Task<InvestorPerformance?> GetByInvestorIdAsync(
        Guid notableInvestorId, CancellationToken ct = default)
    {
        return await _context.InvestorPerformance
            .SingleOrDefaultAsync(p => p.NotableInvestorId == notableInvestorId, ct);
    }
}
