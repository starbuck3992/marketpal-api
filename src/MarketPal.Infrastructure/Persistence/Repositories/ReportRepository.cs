using MarketPal.Application.Common.Interfaces;
using MarketPal.Domain.Reports;
using Microsoft.EntityFrameworkCore;

namespace MarketPal.Infrastructure.Persistence.Repositories;

public class ReportRepository : RepositoryBase<Report>, IReportRepository
{
    private readonly AppDbContext _context;

    public ReportRepository(AppDbContext context) : base(context)
    {
        _context = context;
    }

    public async Task<Report?> GetByIdForUserAsync(Guid reportId, Guid userId, CancellationToken ct = default)
    {
        return await _context.Reports
            .AsNoTracking()
            .SingleOrDefaultAsync(r => r.Id == reportId && r.UserId == userId, ct);
    }

    public async Task<Report?> FindAsync(
        Guid userId, Guid? watchlistId, string type, DateOnly periodStart, CancellationToken ct = default)
    {
        return await _context.Reports
            .AsNoTracking()
            .SingleOrDefaultAsync(r =>
                r.UserId == userId
                && r.WatchlistId == watchlistId
                && r.Type == type
                && r.PeriodStart == periodStart, ct);
    }

    public async Task<List<Report>> GetByWatchlistIdForUserAsync(
        Guid watchlistId, Guid userId, CancellationToken ct = default)
    {
        return await _context.Reports
            .AsNoTracking()
            .Where(r => r.WatchlistId == watchlistId && r.UserId == userId)
            .OrderByDescending(r => r.PeriodStart)
            .ToListAsync(ct);
    }
}
