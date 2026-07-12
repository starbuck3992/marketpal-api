using MarketPal.Domain.Alerts;

namespace MarketPal.Application.Common.Interfaces;

public interface IAlertWatermarkRepository : IRepository<AlertWatermark>
{
    /// <summary>Current evaluation watermark per stock for a dataType. Missing stocks = never evaluated.</summary>
    Task<Dictionary<Guid, DateTime>> GetAsync(string dataType, IReadOnlyCollection<Guid> stockIds, CancellationToken ct = default);

    /// <summary>Advances (upserts) the watermark for one (stock, dataType). Race-safe via ON CONFLICT DO UPDATE.</summary>
    Task UpsertAsync(Guid stockId, string dataType, DateTime lastEvaluatedChangeAt, CancellationToken ct = default);
}
