using MarketPal.Application.Common.Interfaces;
using MarketPal.Domain.Watchlist;
using Microsoft.EntityFrameworkCore;

namespace MarketPal.Infrastructure.Persistence.Repositories;

public class FavoriteStockRepository : RepositoryBase<FavoriteStock>, IFavoriteStockRepository
{
    private readonly AppDbContext _context;

    public FavoriteStockRepository(AppDbContext context) : base(context)
    {
        _context = context;
    }

    public async Task<FavoriteStock?> GetAsync(Guid userId, Guid stockId, CancellationToken ct = default)
    {
        return await _context.FavoriteStocks
            .SingleOrDefaultAsync(f => f.UserId == userId && f.StockId == stockId, ct);
    }

    public async Task<bool> ExistsAsync(Guid userId, Guid stockId, CancellationToken ct = default)
    {
        return await _context.FavoriteStocks
            .AnyAsync(f => f.UserId == userId && f.StockId == stockId, ct);
    }

    public async Task<List<string>> GetFavoriteTickersAsync(Guid userId, CancellationToken ct = default)
    {
        return await _context.FavoriteStocks
            .AsNoTracking()
            .Where(f => f.UserId == userId)
            .OrderByDescending(f => f.CreatedAt)
            .Select(f => f.Stock.Ticker)
            .ToListAsync(ct);
    }

    public async Task<List<Guid>> GetFavoriteStockIdsAsync(Guid userId, CancellationToken ct = default)
    {
        return await _context.FavoriteStocks
            .AsNoTracking()
            .Where(f => f.UserId == userId)
            .Select(f => f.StockId)
            .ToListAsync(ct);
    }

    public void Remove(FavoriteStock entity)
    {
        _context.FavoriteStocks.Remove(entity);
    }
}
