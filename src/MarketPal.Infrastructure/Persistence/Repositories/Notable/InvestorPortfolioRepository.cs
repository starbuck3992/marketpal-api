using MarketPal.Application.Common.Interfaces;
using MarketPal.Domain.Notable;
using Microsoft.EntityFrameworkCore;

namespace MarketPal.Infrastructure.Persistence.Repositories.Notable;

public class InvestorPortfolioRepository : RepositoryBase<InvestorPortfolio>, IInvestorPortfolioRepository
{
    private readonly AppDbContext _context;

    public InvestorPortfolioRepository(AppDbContext context) : base(context)
    {
        _context = context;
    }

    public async Task<List<InvestorPortfolio>> GetByInvestorAndQuarterAsync(
        Guid notableInvestorId, int year, int quarter, CancellationToken ct = default)
    {
        return await _context.InvestorPortfolios
            .Where(p => p.NotableInvestorId == notableInvestorId
                        && p.Year == year
                        && p.Quarter == quarter)
            .ToListAsync(ct);
    }

    public async Task<(List<InvestorPortfolio> Positions, int Total)> GetSnapshotAsync(
        Guid notableInvestorId, int year, int quarter, int skip, int take, CancellationToken ct = default)
    {
        var baseQuery = _context.InvestorPortfolios
            .AsNoTracking()
            .Where(p => p.NotableInvestorId == notableInvestorId
                        && p.Year == year
                        && p.Quarter == quarter);

        var total = await baseQuery.CountAsync(ct);

        var positions = await baseQuery
            .OrderByDescending(p => p.ValueUsd)
            .Skip(skip)
            .Take(take)
            .ToListAsync(ct);

        return (positions, total);
    }

    public async Task<List<(int Year, int Quarter)>> GetAvailableQuartersAsync(
        Guid notableInvestorId, CancellationToken ct = default)
    {
        var rows = await _context.InvestorPortfolios
            .AsNoTracking()
            .Where(p => p.NotableInvestorId == notableInvestorId)
            .Select(p => new { p.Year, p.Quarter })
            .Distinct()
            .OrderByDescending(p => p.Year)
            .ThenByDescending(p => p.Quarter)
            .ToListAsync(ct);

        return rows.Select(r => (r.Year, r.Quarter)).ToList();
    }

    public async Task<(int Year, int Quarter)?> GetLatestQuarterForInvestorAsync(
        Guid notableInvestorId, CancellationToken ct = default)
    {
        var row = await _context.InvestorPortfolios
            .AsNoTracking()
            .Where(p => p.NotableInvestorId == notableInvestorId)
            .OrderByDescending(p => p.Year)
            .ThenByDescending(p => p.Quarter)
            .Select(p => new { p.Year, p.Quarter })
            .FirstOrDefaultAsync(ct);

        return row is null ? null : (row.Year, row.Quarter);
    }

    public async Task<(int Year, int Quarter)?> GetGloballyLatestQuarterAsync(
        CancellationToken ct = default)
    {
        var row = await _context.InvestorPortfolios
            .AsNoTracking()
            .Where(p => p.NotableInvestor!.IsActive && p.NotableInvestor.IsPublic)
            .OrderByDescending(p => p.Year)
            .ThenByDescending(p => p.Quarter)
            .Select(p => new { p.Year, p.Quarter })
            .FirstOrDefaultAsync(ct);

        return row is null ? null : (row.Year, row.Quarter);
    }

    public async Task<List<InvestorPortfolio>> GetForStockAsync(
        Guid? stockId, string ticker, int year, int quarter, CancellationToken ct = default)
    {
        var query = _context.InvestorPortfolios
            .AsNoTracking()
            .Include(p => p.NotableInvestor)
            .Where(p => p.Year == year && p.Quarter == quarter)
            .Where(p => p.NotableInvestor!.IsActive && p.NotableInvestor.IsPublic);

        query = stockId.HasValue
            ? query.Where(p => p.StockId == stockId.Value || p.Symbol == ticker)
            : query.Where(p => p.Symbol == ticker);

        return await query
            .OrderByDescending(p => p.ValueUsd)
            .ToListAsync(ct);
    }
}
