using System.Text;
using MarketPal.Application.Common.Interfaces;
using MarketPal.Domain.Alerts;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using NpgsqlTypes;

namespace MarketPal.Infrastructure.Persistence.Repositories;

public class AlertFireRepository : RepositoryBase<AlertFire>, IAlertFireRepository
{
    private readonly AppDbContext _context;

    public AlertFireRepository(AppDbContext context) : base(context)
    {
        _context = context;
    }

    public async Task<int> InsertPendingIgnoreDuplicatesAsync(IReadOnlyList<AlertFire> fires, CancellationToken ct = default)
    {
        if (fires.Count == 0) return 0;

        // Parameterized multi-row INSERT ... ON CONFLICT DO NOTHING (same idempotent-insert pattern as
        // DashboardReadRepository.MarkReadAsync). The (AlertId, EventKey) unique index is the exactly-once guard.
        var sql = new StringBuilder(
            "INSERT INTO alerts.alert_fires " +
            "(\"Id\", \"AlertId\", \"UserId\", \"EventKey\", \"Status\", \"ObservedValue\", \"ThresholdValueAtFire\", " +
            "\"FiredForPeriod\", \"DeliveryChannelsSnapshot\", \"TriggeredAt\", \"CreatedAt\", \"UpdatedAt\") VALUES ");

        const int cols = 12;
        var parameters = new List<NpgsqlParameter>(fires.Count * cols);

        for (var i = 0; i < fires.Count; i++)
        {
            var b = i * cols;
            if (i > 0) sql.Append(", ");
            sql.Append($"(@p{b}, @p{b + 1}, @p{b + 2}, @p{b + 3}, @p{b + 4}, @p{b + 5}, @p{b + 6}, " +
                       $"@p{b + 7}, @p{b + 8}, @p{b + 9}, @p{b + 10}, @p{b + 11})");

            // The three nullable columns (report-event fires leave ObservedValue/ThresholdValueAtFire/
            // FiredForPeriod null) need an explicit NpgsqlDbType so a null carries its store type.
            var f = fires[i];
            parameters.Add(new NpgsqlParameter($"p{b}", f.Id));
            parameters.Add(new NpgsqlParameter($"p{b + 1}", f.AlertId));
            parameters.Add(new NpgsqlParameter($"p{b + 2}", f.UserId));
            parameters.Add(new NpgsqlParameter($"p{b + 3}", f.EventKey));
            parameters.Add(new NpgsqlParameter($"p{b + 4}", f.Status.ToString()));
            parameters.Add(new NpgsqlParameter($"p{b + 5}", NpgsqlDbType.Numeric) { Value = (object?)f.ObservedValue ?? DBNull.Value });
            parameters.Add(new NpgsqlParameter($"p{b + 6}", NpgsqlDbType.Numeric) { Value = (object?)f.ThresholdValueAtFire ?? DBNull.Value });
            parameters.Add(new NpgsqlParameter($"p{b + 7}", NpgsqlDbType.Text) { Value = (object?)f.FiredForPeriod ?? DBNull.Value });
            parameters.Add(new NpgsqlParameter($"p{b + 8}", f.DeliveryChannelsSnapshot));
            parameters.Add(new NpgsqlParameter($"p{b + 9}", f.TriggeredAt));
            parameters.Add(new NpgsqlParameter($"p{b + 10}", f.CreatedAt));
            parameters.Add(new NpgsqlParameter($"p{b + 11}", f.UpdatedAt));
        }

        sql.Append(" ON CONFLICT (\"AlertId\", \"EventKey\") DO NOTHING");

        return await _context.Database.ExecuteSqlRawAsync(sql.ToString(), parameters, ct);
    }

    public async Task<List<AlertFire>> GetDuePendingAsync(int take, DateTime now, CancellationToken ct = default)
    {
        return await _context.AlertFires
            .AsNoTracking()
            .Include(f => f.Alert)
                .ThenInclude(a => a.Stock)
            .Where(f => f.Status == AlertFireStatus.Pending
                        && (f.NextAttemptAt == null || f.NextAttemptAt <= now))
            .OrderBy(f => f.TriggeredAt)
            .ThenBy(f => f.Id)
            .Take(take)
            .ToListAsync(ct);
    }

    public async Task<bool> TryClaimForDeliveryAsync(
        Guid fireId, int expectedAttemptCount, DateTime now, DateTime leaseUntil, CancellationToken ct = default)
    {
        // Conditional UPDATE = the claim. If a concurrent run already leased it (NextAttemptAt bumped) or
        // advanced its AttemptCount, the WHERE matches 0 rows and this run skips the fire.
        var claimed = await _context.AlertFires
            .Where(f => f.Id == fireId
                        && f.Status == AlertFireStatus.Pending
                        && f.AttemptCount == expectedAttemptCount
                        && (f.NextAttemptAt == null || f.NextAttemptAt <= now))
            .ExecuteUpdateAsync(s => s
                .SetProperty(f => f.NextAttemptAt, leaseUntil)
                .SetProperty(f => f.UpdatedAt, DateTime.UtcNow), ct);
        return claimed > 0;
    }

    public async Task ApplyDeliveryStateAsync(
        Guid fireId, AlertFireStatus status, int attemptCount, DateTime? nextAttemptAt, string? lastError,
        CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        await _context.AlertFires
            .Where(f => f.Id == fireId && f.Status == AlertFireStatus.Pending)
            .ExecuteUpdateAsync(s => s
                .SetProperty(f => f.Status, status)
                .SetProperty(f => f.AttemptCount, attemptCount)
                .SetProperty(f => f.NextAttemptAt, nextAttemptAt)
                .SetProperty(f => f.LastError, lastError)
                .SetProperty(f => f.UpdatedAt, now), ct);
    }

    public async Task<(List<AlertFire> Items, int TotalCount)> GetByUserIdPagedAsync(
        Guid userId, int skip, int take, CancellationToken ct = default)
    {
        var baseQuery = _context.AlertFires
            .AsNoTracking()
            .Where(f => f.UserId == userId);

        var total = await baseQuery.CountAsync(ct);
        if (total == 0) return ([], 0);

        var items = await baseQuery
            .Include(f => f.Alert)
                .ThenInclude(a => a.Stock)
            .OrderByDescending(f => f.TriggeredAt)
            .ThenBy(f => f.Id) // stable tiebreaker for deterministic paging
            .Skip(skip)
            .Take(take)
            .ToListAsync(ct);

        return (items, total);
    }
}
