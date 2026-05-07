using MarketPal.Application.Common.Interfaces;
using MarketPal.Domain.News;
using Microsoft.EntityFrameworkCore;

namespace MarketPal.Infrastructure.Persistence.Repositories;

public class StockNewsRepository : RepositoryBase<StockNews>, IStockNewsRepository
{
    private readonly AppDbContext _context;

    public StockNewsRepository(AppDbContext context) : base(context)
    {
        _context = context;
    }

    public async Task<HashSet<string>> GetExistingUrlsAsync(
        IEnumerable<string> urls, CancellationToken ct = default)
    {
        var urlList = urls.ToList();
        var existing = await _context.StockNews
            .Where(n => urlList.Contains(n.Url))
            .Select(n => n.Url)
            .ToListAsync(ct);
        return existing.ToHashSet();
    }

    public async Task<int> CountByStockIdAsync(Guid stockId, CancellationToken ct = default)
    {
        return await _context.StockNews
            .Where(n => n.StockId == stockId)
            .CountAsync(ct);
    }

    public async Task<List<StockNews>> GetByStockIdAsync(
        Guid stockId, int limit, int offset, CancellationToken ct = default)
    {
        return await _context.StockNews
            .Where(n => n.StockId == stockId)
            .OrderByDescending(n => n.PublishedDate)
            .Skip(offset)
            .Take(limit)
            .ToListAsync(ct);
    }

    public async Task<List<StockNews>> GetByStockIdAsync(Guid stockId, DateTime dateFrom, DateTime dateTo, CancellationToken ct = default)
    {
        return await _context.StockNews
            .Where(n => n.StockId == stockId && n.PublishedDate >= dateFrom && n.PublishedDate <= dateTo)
            .OrderByDescending(n => n.PublishedDate)
            .ToListAsync(ct);
    }
}
