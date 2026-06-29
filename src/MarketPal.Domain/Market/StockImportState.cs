using MarketPal.Domain.Common;

namespace MarketPal.Domain.Market;

/// <summary>
/// Tracks when on-demand FMP data of a given type was last imported for a stock, so read handlers
/// can throttle refetches (e.g. re-pull insider trades only if the last import is older than the
/// staleness window). One row per (StockId, DataType). Generic so other on-demand imports
/// (key metrics, ratios, …) can reuse the same throttle.
/// </summary>
public class StockImportState : BaseEntity
{
    public Guid StockId { get; set; }
    public required string DataType { get; set; }
    public DateTime LastImportedAt { get; set; }
}
