using MarketPal.Application.Common.Interfaces;
using MarketPal.Domain.Investors;
using Microsoft.EntityFrameworkCore;

namespace MarketPal.Infrastructure.Persistence.Repositories.Investors;

public class StockPositionsSummaryRepository : RepositoryBase<StockPositionsSummary>, IStockPositionsSummaryRepository
{
    private readonly AppDbContext _context;

    public StockPositionsSummaryRepository(AppDbContext context) : base(context)
    {
        _context = context;
    }

    public async Task<StockPositionsSummary?> GetAsync(
        string symbol, int year, int quarter, CancellationToken ct = default)
    {
        return await _context.StockPositionsSummaries
            .SingleOrDefaultAsync(s => s.Symbol == symbol && s.Year == year && s.Quarter == quarter, ct);
    }

    public async Task<List<StockPositionsSummary>> GetAllForSymbolAsync(
        string symbol, CancellationToken ct = default)
    {
        return await _context.StockPositionsSummaries
            .AsNoTracking()
            .Where(s => s.Symbol == symbol)
            .OrderBy(s => s.Year).ThenBy(s => s.Quarter)
            .ToListAsync(ct);
    }
}
