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

    public async Task<RatiosTtm?> GetByStockIdAsync(Guid stockId, CancellationToken ct = default)
    {
        return await _context.RatiosTtm
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.StockId == stockId, ct);
    }

    public async Task<List<RatiosTtm>> GetByStockIdsAsync(List<Guid> stockIds, CancellationToken ct = default)
    {
        return await _context.RatiosTtm
            .AsNoTracking()
            .Where(r => stockIds.Contains(r.StockId))
            .ToListAsync(ct);
    }
}
