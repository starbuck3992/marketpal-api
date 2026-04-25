using MarketPal.Application.Common.Interfaces;
using MarketPal.Domain.Financials;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace MarketPal.Infrastructure.Persistence.Repositories;

public class EarningsCalendarRepository : RepositoryBase<EarningsCalendar>, IEarningsCalendarRepository
{
    private const int InsertBatchSize = 2000;

    private readonly AppDbContext _context;
    private readonly ILogger<EarningsCalendarRepository> _logger;

    public EarningsCalendarRepository(AppDbContext context, ILogger<EarningsCalendarRepository> logger) : base(context)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<List<EarningsCalendar>> GetByDateRangeAsync(
        DateOnly from, DateOnly to, IEnumerable<string>? tickers = null, CancellationToken ct = default)
    {
        var query = _context.EarningsCalendars
            .AsNoTracking()
            .Include(e => e.Stock)
                .ThenInclude(s => s.Quote)
            .Where(e => e.Date >= from && e.Date <= to);

        if (tickers is not null)
        {
            var normalized = tickers.Select(t => t.ToUpper()).ToList();
            query = query.Where(e => normalized.Contains(e.Stock.Ticker.ToUpper()));
        }

        return await query
            .OrderBy(e => e.Date)
            .ToListAsync(ct);
    }

    public async Task<(int Deleted, int Inserted)> ReplaceForStocksInRangeAsync(
        IEnumerable<Guid> stockIds,
        DateOnly from,
        DateOnly to,
        List<EarningsCalendar> newRecords,
        CancellationToken ct = default)
    {
        // Empty-input guard: a destructive op on no input must be a no-op, never
        // "delete everything for these stocks with nothing to replace it".
        if (newRecords.Count == 0)
            return (0, 0);

        var ids = stockIds.ToList();
        if (ids.Count == 0)
            return (0, 0);

        // EnableRetryOnFailure is configured on the DbContext, which forbids manual
        // BeginTransactionAsync without an execution strategy wrap. The whole body may
        // re-execute on transient failure — it is idempotent because newRecords is the
        // caller's immutable input and no shared mutable state is touched.
        var strategy = _context.Database.CreateExecutionStrategy();

        return await strategy.ExecuteAsync(async () =>
        {
            await using var tx = await _context.Database.BeginTransactionAsync(ct);

            var deleted = await _context.EarningsCalendars
                .Where(e => ids.Contains(e.StockId) && e.Date >= from && e.Date <= to)
                .ExecuteDeleteAsync(ct);

            var totalBatches = (newRecords.Count + InsertBatchSize - 1) / InsertBatchSize;
            var inserted = 0;

            for (var i = 0; i < newRecords.Count; i += InsertBatchSize)
            {
                var count = Math.Min(InsertBatchSize, newRecords.Count - i);
                var batch = newRecords.GetRange(i, count);
                _context.EarningsCalendars.AddRange(batch);
                inserted += await _context.SaveChangesAsync(ct);
                _context.ChangeTracker.Clear();
                _logger.LogInformation(
                    "EarningsCalendar replace: inserted batch {BatchNum}/{TotalBatches} ({BatchCount} records)",
                    i / InsertBatchSize + 1, totalBatches, count);
            }

            await tx.CommitAsync(ct);
            return (deleted, inserted);
        });
    }
}
