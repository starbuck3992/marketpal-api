using MarketPal.Application.Common.Interfaces;
using MarketPal.Domain.Financials;
using Microsoft.EntityFrameworkCore;

namespace MarketPal.Infrastructure.Persistence.Repositories;

public class InsiderTradeRepository : RepositoryBase<InsiderTrade>, IInsiderTradeRepository
{
    private readonly AppDbContext _context;

    public InsiderTradeRepository(AppDbContext context) : base(context)
    {
        _context = context;
    }

    public async Task<HashSet<string>> GetExistingUrlsAsync(
        IEnumerable<string> urls, CancellationToken ct = default)
    {
        var urlList = urls.ToList();
        var existing = await _context.InsiderTrades
            .Where(e => urlList.Contains(e.Url))
            .Select(e => e.Url)
            .ToListAsync(ct);

        return existing.ToHashSet();
    }

    public async Task<List<InsiderTrade>> GetByStockIdAsync(
        Guid stockId, int limit, int offset, CancellationToken ct = default)
    {
        return await _context.InsiderTrades
            .Where(e => e.StockId == stockId)
            .OrderByDescending(e => e.TransactionDate)
            .Skip(offset)
            .Take(limit)
            .ToListAsync(ct);
    }
}
