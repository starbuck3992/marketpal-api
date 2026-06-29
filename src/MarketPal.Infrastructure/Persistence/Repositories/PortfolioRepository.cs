using MarketPal.Application.Common.Interfaces;
using MarketPal.Domain.Portfolio;
using Microsoft.EntityFrameworkCore;

namespace MarketPal.Infrastructure.Persistence.Repositories;

public class PortfolioRepository : RepositoryBase<PortfolioHolding>, IPortfolioRepository
{
    private readonly AppDbContext _context;

    public PortfolioRepository(AppDbContext context) : base(context)
    {
        _context = context;
    }

    public async Task<List<PortfolioHolding>> GetHoldingsAsync(Guid userId, CancellationToken ct = default)
    {
        return await _context.PortfolioHoldings
            .AsNoTracking()
            .Include(h => h.Stock).ThenInclude(s => s.Quote)
            .Where(h => h.UserId == userId)
            .OrderBy(h => h.CreatedAt)
            .ToListAsync(ct);
    }

    public async Task<List<Guid>> GetHoldingStockIdsAsync(Guid userId, CancellationToken ct = default)
    {
        return await _context.PortfolioHoldings
            .AsNoTracking()
            .Where(h => h.UserId == userId)
            .Select(h => h.StockId)
            .ToListAsync(ct);
    }

    public async Task<HashSet<Guid>> GetExistingStockIdsAsync(
        Guid userId, List<Guid> stockIds, CancellationToken ct = default)
    {
        var existing = await _context.PortfolioHoldings
            .AsNoTracking()
            .Where(h => h.UserId == userId && stockIds.Contains(h.StockId))
            .Select(h => h.StockId)
            .ToListAsync(ct);

        return existing.ToHashSet();
    }

    public void AddHoldings(List<PortfolioHolding> entities)
    {
        _context.PortfolioHoldings.AddRange(entities);
    }

    public async Task<int> RemoveHoldingsAsync(Guid userId, List<Guid> stockIds, CancellationToken ct = default)
    {
        return await _context.PortfolioHoldings
            .Where(h => h.UserId == userId && stockIds.Contains(h.StockId))
            .ExecuteDeleteAsync(ct);
    }
}
