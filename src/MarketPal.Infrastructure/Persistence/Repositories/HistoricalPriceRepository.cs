using System.Text;
using MarketPal.Application.Common.Interfaces;
using MarketPal.Domain.Market;
using Microsoft.EntityFrameworkCore;

namespace MarketPal.Infrastructure.Persistence.Repositories;

public class HistoricalPriceRepository : RepositoryBase<HistoricalPrice>, IHistoricalPriceRepository
{
    private readonly AppDbContext _context;

    public HistoricalPriceRepository(AppDbContext context) : base(context)
    {
        _context = context;
    }

    public async Task<DateOnly?> GetLatestDateAsync(Guid stockId, PriceWindow window, CancellationToken ct = default)
    {
        // Nullable projection so MAX over zero rows materializes as null instead of throwing.
        return await _context.HistoricalPrices
            .AsNoTracking()
            .Where(p => p.StockId == stockId && p.Window == window)
            .Select(p => (DateOnly?)p.Date)
            .MaxAsync(ct);
    }

    public async Task<int> UpsertAsync(IReadOnlyList<HistoricalPrice> prices, CancellationToken ct = default)
    {
        if (prices.Count == 0) return 0;

        // Batch to stay well under Postgres' 65535-parameter cap (8 params/row).
        const int batchSize = 1000;
        var inserted = 0;
        for (var start = 0; start < prices.Count; start += batchSize)
        {
            var batch = prices.Skip(start).Take(batchSize).ToList();
            inserted += await UpsertBatchAsync(batch, ct);
        }

        return inserted;
    }

    // EF Core has no native upsert. A parameterized INSERT ... ON CONFLICT DO NOTHING keeps ingest
    // idempotent and race-safe on the (StockId, Window, Date) unique index; the affected-row count is
    // exactly the number of rows newly inserted. EOD levels are immutable, so DO NOTHING (not DO UPDATE)
    // is correct — an overlapping re-fetch of the latest stored day is simply skipped.
    private async Task<int> UpsertBatchAsync(IReadOnlyList<HistoricalPrice> batch, CancellationToken ct)
    {
        const int columns = 8;
        var now = DateTime.UtcNow;

        var sql = new StringBuilder(
            "INSERT INTO market.historical_prices " +
            "(\"Id\", \"StockId\", \"Date\", \"Price\", \"Volume\", \"Window\", \"CreatedAt\", \"UpdatedAt\") VALUES ");
        var args = new List<object>(batch.Count * columns);

        for (var i = 0; i < batch.Count; i++)
        {
            var b = i * columns;
            if (i > 0) sql.Append(", ");
            sql.Append($"({{{b}}}, {{{b + 1}}}, {{{b + 2}}}, {{{b + 3}}}, {{{b + 4}}}, {{{b + 5}}}, {{{b + 6}}}, {{{b + 7}}})");

            var p = batch[i];
            args.Add(Guid.NewGuid());
            args.Add(p.StockId);
            args.Add(p.Date);
            args.Add(p.Price);
            args.Add(p.Volume);
            args.Add(p.Window.ToString());
            args.Add(now);
            args.Add(now);
        }

        sql.Append(" ON CONFLICT (\"StockId\", \"Window\", \"Date\") DO NOTHING");

        return await _context.Database.ExecuteSqlRawAsync(sql.ToString(), args, ct);
    }
}
