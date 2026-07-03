using MarketPal.Application.Common.Interfaces;
using MarketPal.Domain.Market;
using Microsoft.EntityFrameworkCore;

namespace MarketPal.Infrastructure.Persistence.Repositories;

public class StockQuoteRepository : RepositoryBase<StockQuote>, IStockQuoteRepository
{
    private readonly AppDbContext _context;

    public StockQuoteRepository(AppDbContext context) : base(context)
    {
        _context = context;
    }

    public async Task<List<StockQuote>> GetByStockIdsAsync(List<Guid> stockIds, CancellationToken ct = default)
    {
        return await _context.StockQuotes
            .Where(q => stockIds.Contains(q.StockId))
            .ToListAsync(ct);
    }

    public async Task<decimal?> GetSharesOutstandingAsync(Guid stockId, CancellationToken ct = default)
    {
        return await _context.StockQuotes
            .AsNoTracking()
            .Where(q => q.StockId == stockId)
            .Select(q => q.SharesOutstanding)
            .FirstOrDefaultAsync(ct);
    }
}
