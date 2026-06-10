using MarketPal.Application.Common.Interfaces;
using MarketPal.Domain.Notable;
using Microsoft.EntityFrameworkCore;

namespace MarketPal.Infrastructure.Persistence.Repositories.Notable;

public class NotableInvestorRepository : RepositoryBase<NotableInvestor>, INotableInvestorRepository
{
    private readonly AppDbContext _context;

    public NotableInvestorRepository(AppDbContext context) : base(context)
    {
        _context = context;
    }

    public async Task<Dictionary<string, NotableInvestor>> GetByCiksAsync(
        IReadOnlyCollection<string> ciks, CancellationToken ct = default)
    {
        var matches = await _context.NotableInvestors
            .Where(n => ciks.Contains(n.Cik))
            .ToListAsync(ct);

        return matches.ToDictionary(n => n.Cik);
    }

    public async Task<List<NotableInvestor>> GetActiveAsync(CancellationToken ct = default)
    {
        return await _context.NotableInvestors
            .AsNoTracking()
            .Where(n => n.IsActive)
            .ToListAsync(ct);
    }
}
