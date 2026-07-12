using MarketPal.Domain.Common;

namespace MarketPal.Domain.Investors;

/// <summary>
/// One quarter of a filer's portfolio performance, as computed by FMP from its
/// 13F history. Powers the cumulative investor-vs-S&amp;P-500 series.
/// </summary>
public class FilerPerformancePoint : BaseEntity
{
    public Guid FilerId { get; set; }
    public Filer? Filer { get; set; }

    public int Year { get; set; }
    public int Quarter { get; set; }

    /// <summary>Portfolio return for this quarter, percent (FMP `performancePercentage`).</summary>
    public decimal? ReturnPct { get; set; }

    /// <summary>This quarter's return relative to the S&amp;P 500, percentage points (FMP `performanceRelativeToSP500Percentage`).</summary>
    public decimal? VsSpyPct { get; set; }

    /// <summary>Portfolio market value at quarter end, whole USD (FMP `marketValue`) — AUM-over-time.</summary>
    public decimal? MarketValue { get; set; }
}
