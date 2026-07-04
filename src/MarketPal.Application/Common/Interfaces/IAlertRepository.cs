using MarketPal.Domain.Alerts;

namespace MarketPal.Application.Common.Interfaces;

public interface IAlertRepository : IRepository<Alert>
{
    /// <summary>All of a user's alerts, newest-created last, with the Stock included (for the ticker).</summary>
    Task<List<Alert>> GetByUserIdAsync(Guid userId, CancellationToken ct = default);

    /// <summary>A single alert scoped to its owner (tracked, Stock included). Null if not the user's.</summary>
    Task<Alert?> GetByIdForUserAsync(Guid alertId, Guid userId, CancellationToken ct = default);

    Task<int> CountByUserIdAsync(Guid userId, CancellationToken ct = default);

    Task<bool> ExistsByNameAsync(Guid userId, string name, Guid? excludeAlertId = null, CancellationToken ct = default);

    Task<bool> MetricAlertExistsAsync(
        Guid userId, Guid stockId, string metricName, AlertOperator op, decimal threshold, AlertFrequency frequency,
        CancellationToken ct = default);

    Task<bool> ReportAlertExistsAsync(Guid userId, Guid stockId, ReportEventType eventType, CancellationToken ct = default);

    /// <summary>Deletes the alert only if it belongs to the user. Returns rows deleted (0 = not found/not owner).</summary>
    Task<int> DeleteForUserAsync(Guid alertId, Guid userId, CancellationToken ct = default);
}
