using MarketPal.Application.Common.Interfaces;
using MarketPal.Domain.Financials;
using Microsoft.EntityFrameworkCore;

namespace MarketPal.Infrastructure.Persistence.Repositories;

public class KeyMetricsTtmRepository : RepositoryBase<KeyMetricsTtm>, IKeyMetricsTtmRepository
{
    private readonly AppDbContext _context;

    public KeyMetricsTtmRepository(AppDbContext context) : base(context)
    {
        _context = context;
    }

    public async Task<KeyMetricsTtm?> GetByStockIdAsync(Guid stockId, CancellationToken ct = default)
    {
        return await _context.KeyMetricsTtm
            .AsNoTracking()
            .FirstOrDefaultAsync(k => k.StockId == stockId, ct);
    }

    public async Task<List<KeyMetricsTtm>> GetByStockIdsAsync(List<Guid> stockIds, CancellationToken ct = default)
    {
        return await _context.KeyMetricsTtm
            .AsNoTracking()
            .Where(k => stockIds.Contains(k.StockId))
            .ToListAsync(ct);
    }
}