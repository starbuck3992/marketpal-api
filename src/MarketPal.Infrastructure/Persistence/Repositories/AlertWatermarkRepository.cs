using MarketPal.Application.Common.Interfaces;
using MarketPal.Domain.Alerts;
using Microsoft.EntityFrameworkCore;

namespace MarketPal.Infrastructure.Persistence.Repositories;

public class AlertWatermarkRepository : RepositoryBase<AlertWatermark>, IAlertWatermarkRepository
{
    private readonly AppDbContext _context;

    public AlertWatermarkRepository(AppDbContext context) : base(context)
    {
        _context = context;
    }

    public async Task<Dictionary<Guid, DateTime>> GetAsync(
        string dataType, IReadOnlyCollection<Guid> stockIds, CancellationToken ct = default)
    {
        if (stockIds.Count == 0) return new Dictionary<Guid, DateTime>();

        var rows = await _context.AlertWatermarks
            .AsNoTracking()
            .Where(w => w.DataType == dataType && stockIds.Contains(w.StockId))
            .Select(w => new { w.StockId, w.LastEvaluatedChangeAt })
            .ToListAsync(ct);

        return rows.ToDictionary(r => r.StockId, r => r.LastEvaluatedChangeAt);
    }

    public async Task UpsertAsync(Guid stockId, string dataType, DateTime lastEvaluatedChangeAt, CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        const string sql =
            "INSERT INTO alerts.alert_watermarks (\"Id\", \"StockId\", \"DataType\", \"LastEvaluatedChangeAt\", \"CreatedAt\", \"UpdatedAt\") " +
            "VALUES ({0}, {1}, {2}, {3}, {4}, {5}) " +
            "ON CONFLICT (\"StockId\", \"DataType\") DO UPDATE SET " +
            "\"LastEvaluatedChangeAt\" = EXCLUDED.\"LastEvaluatedChangeAt\", \"UpdatedAt\" = EXCLUDED.\"UpdatedAt\"";

        var args = new object[] { Guid.NewGuid(), stockId, dataType, lastEvaluatedChangeAt, now, now };
        await _context.Database.ExecuteSqlRawAsync(sql, args, ct);
    }
}
