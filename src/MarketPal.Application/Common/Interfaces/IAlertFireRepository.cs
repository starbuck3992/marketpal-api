using MarketPal.Domain.Alerts;

namespace MarketPal.Application.Common.Interfaces;

public interface IAlertFireRepository : IRepository<AlertFire>
{
    /// <summary>
    /// Inserts Pending fires, skipping any that already exist (UNIQUE (AlertId, EventKey)) via
    /// INSERT … ON CONFLICT DO NOTHING. Returns the number newly inserted. Idempotent — a replay of the
    /// same evaluation window collapses to the existing rows, so an alert never fires twice per event.
    /// </summary>
    Task<int> InsertPendingIgnoreDuplicatesAsync(IReadOnlyList<AlertFire> fires, CancellationToken ct = default);
}
