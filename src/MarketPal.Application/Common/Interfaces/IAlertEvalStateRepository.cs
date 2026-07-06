using MarketPal.Domain.Alerts;

namespace MarketPal.Application.Common.Interfaces;

/// <summary>Read snapshot of an alert's transition state (drives rising-edge firing).</summary>
public record AlertEvalSnapshot(bool? LastConditionMet, decimal? LastEvaluatedValue, DateTime? LastFiredAt);

public interface IAlertEvalStateRepository : IRepository<AlertEvalState>
{
    /// <summary>Transition snapshots keyed by AlertId; alerts never evaluated are absent from the map.</summary>
    Task<Dictionary<Guid, AlertEvalSnapshot>> GetByAlertIdsAsync(IReadOnlyCollection<Guid> alertIds, CancellationToken ct = default);

    /// <summary>Upserts an alert's transition state. Race-safe via ON CONFLICT (AlertId) DO UPDATE.</summary>
    Task UpsertAsync(Guid alertId, bool? lastConditionMet, decimal? lastEvaluatedValue, DateTime? lastFiredAt, CancellationToken ct = default);
}
