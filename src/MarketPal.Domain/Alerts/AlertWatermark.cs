using MarketPal.Domain.Common;

namespace MarketPal.Domain.Alerts;

/// <summary>
/// The evaluation cursor: how far the alert evaluator has processed a given (stock, dataType).
/// Distinct from market.StockImportState (which tracks IMPORT freshness) — this tracks EVALUATION
/// progress. Loose-coupled to the stock (StockId column, no FK) like StockImportState; a dangling
/// watermark for a removed stock is harmless. Advanced only inside the same transaction as the fires
/// it accounts for, so a crash mid-run just re-selects the un-advanced stocks next cycle.
/// </summary>
public class AlertWatermark : BaseEntity
{
    public Guid StockId { get; set; }
    public required string DataType { get; set; }       // see AlertDataTypes (Metric | Earnings | Insider)
    public DateTime LastEvaluatedChangeAt { get; set; }  // max source-change timestamp already evaluated
}
