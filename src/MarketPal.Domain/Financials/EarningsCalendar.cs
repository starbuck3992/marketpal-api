using MarketPal.Domain.Common;
using MarketPal.Domain.Market;

namespace MarketPal.Domain.Financials;

public class EarningsCalendar : BaseEntity
{
    public Guid StockId { get; set; }
    public required DateOnly Date { get; set; }
    public decimal? EpsActual { get; set; }
    public decimal? EpsEstimated { get; set; }
    public decimal? RevenueActual { get; set; }
    public decimal? RevenueEstimated { get; set; }
    public string? AnnouncementTime { get; set; }
    public DateOnly? FmpLastUpdated { get; set; }

    // Stamped the moment EpsActual/RevenueActual first goes null → non-null (actuals reported).
    // The alert evaluator's "earnings actuals landed" signal; preserved across re-imports (upsert).
    public DateTime? ActualsLandedAt { get; set; }

    // ── Navigation ───────────────────────────────────────────────────────
    public Stock Stock { get; set; } = null!;
}
