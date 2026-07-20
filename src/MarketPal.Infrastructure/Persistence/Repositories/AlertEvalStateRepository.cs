using MarketPal.Application.Common.Interfaces;
using MarketPal.Domain.Alerts;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using NpgsqlTypes;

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
            "VALUES (@id, @alertId, @lastConditionMet, @lastEvaluatedValue, @lastFiredAt, @createdAt, @updatedAt) " +
            "ON CONFLICT (\"AlertId\") DO UPDATE SET " +
            "\"LastConditionMet\" = EXCLUDED.\"LastConditionMet\", " +
            "\"LastEvaluatedValue\" = EXCLUDED.\"LastEvaluatedValue\", " +
            "\"LastFiredAt\" = EXCLUDED.\"LastFiredAt\", " +
            "\"UpdatedAt\" = EXCLUDED.\"UpdatedAt\"";

        // Nullable columns need an explicit NpgsqlDbType so a null still carries its store type —
        // otherwise Npgsql sees a bare DBNull and can't map it. Non-null params infer from the value.
        var parameters = new[]
        {
            new NpgsqlParameter("id", Guid.NewGuid()),
            new NpgsqlParameter("alertId", alertId),
            new NpgsqlParameter("lastConditionMet", NpgsqlDbType.Boolean) { Value = (object?)lastConditionMet ?? DBNull.Value },
            new NpgsqlParameter("lastEvaluatedValue", NpgsqlDbType.Numeric) { Value = (object?)lastEvaluatedValue ?? DBNull.Value },
            new NpgsqlParameter("lastFiredAt", NpgsqlDbType.TimestampTz) { Value = (object?)lastFiredAt ?? DBNull.Value },
            new NpgsqlParameter("createdAt", now),
            new NpgsqlParameter("updatedAt", now)
        };
        await _context.Database.ExecuteSqlRawAsync(sql, parameters, ct);
    }
}
