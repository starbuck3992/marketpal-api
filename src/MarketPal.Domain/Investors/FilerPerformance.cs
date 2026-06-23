using MarketPal.Domain.Common;

namespace MarketPal.Domain.Investors;

public class FilerPerformance : BaseEntity
{
    public Guid FilerId { get; set; }
    public Filer? Filer { get; set; }

    public decimal? MarketValue { get; set; }
    public int? PositionsCount { get; set; }
    public decimal? AverageHoldingPeriodQuarters { get; set; }
    public decimal? Turnover { get; set; }

    public decimal? Performance1Year { get; set; }
    public decimal? Performance3Year { get; set; }
    public decimal? Performance5Year { get; set; }
    public decimal? PerformanceSinceInception { get; set; }

    public decimal? PerfVsSpy1Year { get; set; }
    public decimal? PerfVsSpy3Year { get; set; }
    public decimal? PerfVsSpy5Year { get; set; }
    public decimal? PerfVsSpySinceInception { get; set; }

    public DateTime? LastFilingDate { get; set; }
    public string? LastQuarter { get; set; }
}
