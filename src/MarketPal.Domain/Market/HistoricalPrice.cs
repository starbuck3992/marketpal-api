using MarketPal.Domain.Common;

namespace MarketPal.Domain.Market;

/// <summary>
/// One end-of-day price point for an instrument (currently the ^SP500TR benchmark index)
/// at a given window granularity. The time-series companion to the current-only StockQuote;
/// mirrors the investors.performance_points shape at daily granularity.
/// </summary>
public class HistoricalPrice : BaseEntity
{
    public Guid StockId { get; set; }
    public Stock? Stock { get; set; }

    /// <summary>The date this price is for (period-end date for non-daily windows).</summary>
    public DateOnly Date { get; set; }

    /// <summary>Close / index level for the period, in the instrument's currency.</summary>
    public decimal Price { get; set; }

    /// <summary>Reported volume (0 for indices such as ^SP500TR).</summary>
    public long Volume { get; set; }

    /// <summary>Granularity of this point. Daily today; Weekly/Monthly reserved.</summary>
    public PriceWindow Window { get; set; } = PriceWindow.Daily;
}
