using MarketPal.Domain.Common;

namespace MarketPal.Domain.Notable;

public class InvestorPerformance : BaseEntity
{
    public Guid NotableInvestorId { get; set; }
    public NotableInvestor? NotableInvestor { get; set; }

    public long PortfolioSize { get; set; }
    public int PositionsCount { get; set; }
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
