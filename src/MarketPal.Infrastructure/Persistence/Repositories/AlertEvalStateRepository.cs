using MarketPal.Application.Common.Interfaces;
using MarketPal.Domain.Alerts;
using Microsoft.EntityFrameworkCore;

namespace MarketPal.Infrastructure.Persistence.Repositories;

public class AlertEvalStateRepository : RepositoryBase<AlertEvalState>, IAlertEvalStateRepository
{
    private readonly AppDbContext _context;

    public AlertEvalStateRepository(AppDbContext context) : base(context)
    {
        _context = context;
    }

    public async Task<Dictionary<Guid, AlertEvalSnapshot>> GetByAlertIdsAsync(
        IReadOnlyCollection<Guid> alertIds, CancellationToken ct = default)
    {
        if (alertIds.Count == 0) return new Dictionary<Guid, AlertEvalSnapshot>();

        var rows = await _context.AlertEvalStates
            .AsNoTracking()
            .Where(s => alertIds.Contains(s.AlertId))
            .Select(s => new { s.AlertId, s.LastConditionMet, s.LastEvaluatedValue, s.LastFiredAt })
            .ToListAsync(ct);

        return rows.ToDictionary(
            r => r.AlertId,
            r => new AlertEvalSnapshot(r.LastConditionMet, r.LastEvaluatedValue, r.LastFiredAt));
    }

    public async Task UpsertAsync(
        Guid alertId, bool? lastConditionMet, decimal? lastEvaluatedValue, DateTime? lastFiredAt, CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        const string sql =
            "INSERT INTO alerts.alert_eval_states (\"Id\", \"AlertId\", \"LastConditionMet\", \"LastEvaluatedValue\", \"LastFiredAt\", \"CreatedAt\", \"UpdatedAt\") " +
            "VALUES ({0}, {1}, {2}, {3}, {4}, {5}, {6}) " +
            "ON CONFLICT (\"AlertId\") DO UPDATE SET " +
            "\"LastConditionMet\" = EXCLUDED.\"LastConditionMet\", " +
            "\"LastEvaluatedValue\" = EXCLUDED.\"LastEvaluatedValue\", " +
            "\"LastFiredAt\" = EXCLUDED.\"LastFiredAt\", " +
            "\"UpdatedAt\" = EXCLUDED.\"UpdatedAt\"";

        var args = new object[]
        {
            Guid.NewGuid(), alertId,
            (object?)lastConditionMet ?? DBNull.Value,
            (object?)lastEvaluatedValue ?? DBNull.Value,
            (object?)lastFiredAt ?? DBNull.Value,
            now, now
        };
        await _context.Database.ExecuteSqlRawAsync(sql, args, ct);
    }
}
