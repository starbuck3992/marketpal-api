using MarketPal.Application.Common.Interfaces;
using MarketPal.Domain.Notable;
using Microsoft.EntityFrameworkCore;

namespace MarketPal.Infrastructure.Persistence.Repositories.Notable;

public class InvestorSectorRepository : RepositoryBase<InvestorSector>, IInvestorSectorRepository
{
    private readonly AppDbContext _context;

    public InvestorSectorRepository(AppDbContext context) : base(context)
    {
        _context = context;
    }

    public async Task<List<InvestorSector>> GetByInvestorAndQuarterAsync(
        Guid notableInvestorId, int year, int quarter, CancellationToken ct = default)
    {
        return await _context.InvestorSectors
            .Where(s => s.NotableInvestorId == notableInvestorId
                        && s.Year == year
                        && s.Quarter == quarter)
            .ToListAsync(ct);
    }

    public async Task<List<InvestorSector>> GetSnapshotAsync(
        Guid notableInvestorId, int year, int quarter, CancellationToken ct = default)
    {
        return await _context.InvestorSectors
            .AsNoTracking()
            .Where(s => s.NotableInvestorId == notableInvestorId
                        && s.Year == year
                        && s.Quarter == quarter)
            .OrderByDescending(s => s.Weight)
            .ToListAsync(ct);
    }
}
