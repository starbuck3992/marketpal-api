using MarketPal.Application.Common.Interfaces;
using MarketPal.Domain.Financials;
using Microsoft.EntityFrameworkCore;

namespace MarketPal.Infrastructure.Persistence.Repositories;

public class RatiosTtmRepository : RepositoryBase<RatiosTtm>, IRatiosTtmRepository
{
    private readonly AppDbContext _context;

    public RatiosTtmRepository(AppDbContext context) : base(context)
    {
        _context = context;
    }

    public async Task<List<RatiosTtm>> GetByStockIdsAsync(List<Guid> stockIds, CancellationToken ct = default)
    {
        return await _context.RatiosTtm
            .Where(r => stockIds.Contains(r.StockId))
            .ToListAsync(ct);
    }
}
