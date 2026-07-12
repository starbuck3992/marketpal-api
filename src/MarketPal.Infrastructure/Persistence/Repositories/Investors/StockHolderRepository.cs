using MarketPal.Application.Common.Interfaces;
using MarketPal.Domain.Investors;
using Microsoft.EntityFrameworkCore;

namespace MarketPal.Infrastructure.Persistence.Repositories.Investors;

public class StockHolderRepository : RepositoryBase<StockHolder>, IStockHolderRepository
{
    private readonly AppDbContext _context;

    public StockHolderRepository(AppDbContext context) : base(context)
    {
        _context = context;
    }

    public async Task<bool> ExistsForQuarterAsync(
        string symbol, int year, int quarter, CancellationToken ct = default)
    {
        return await _context.StockHolders
            .AsNoTracking()
            .AnyAsync(h => h.Symbol == symbol && h.Year == year && h.Quarter == quarter, ct);
    }

    public async Task<(List<StockHolder> Items, int Total)> GetPagedAsync(
        string symbol, int year, int quarter, int page, int pageSize, CancellationToken ct = default)
    {
        var query = _context.StockHolders
            .AsNoTracking()
            .Where(h => h.Symbol == symbol && h.Year == year && h.Quarter == quarter);

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderByDescending(h => h.ValueUsd)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return (items, total);
    }

    public async Task<int> DeleteForQuarterAsync(
        string symbol, int year, int quarter, CancellationToken ct = default)
    {
        return await _context.StockHolders
            .Where(h => h.Symbol == symbol && h.Year == year && h.Quarter == quarter)
            .ExecuteDeleteAsync(ct);
    }
}
