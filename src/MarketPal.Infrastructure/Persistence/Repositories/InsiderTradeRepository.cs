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

    public async Task<HashSet<(string Url, decimal SecuritiesTransacted, DateTime TransactionDate, string? SecurityName)>>
        GetExistingCompositeKeysAsync(Guid stockId, IEnumerable<string> urls, CancellationToken ct = default)
    {
        var urlList = urls.ToList();
        var existing = await _context.InsiderTrades
            .Where(e => e.StockId == stockId && urlList.Contains(e.Url))
            .Select(e => new { e.Url, e.SecuritiesTransacted, e.TransactionDate, e.SecurityName })
            .ToListAsync(ct);
        return existing.Select(e => (e.Url, e.SecuritiesTransacted, e.TransactionDate, e.SecurityName)).ToHashSet();
    }

    public async Task<int> CountByStockIdAsync(Guid stockId, CancellationToken ct = default)
    {
        return await _context.InsiderTrades
            .Where(e => e.StockId == stockId)
            .CountAsync(ct);
    }

    public async Task<List<InsiderTrade>> GetByStockIdAsync(
        Guid stockId, DateTime from, DateTime to, CancellationToken ct = default)
    {
        return await _context.InsiderTrades
            .Where(e => e.StockId == stockId)
            .Where(e => e.TransactionDate >= from && e.TransactionDate <= to).ToListAsync(ct);
    }
}
