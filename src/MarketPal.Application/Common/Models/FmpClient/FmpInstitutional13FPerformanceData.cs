namespace MarketPal.Application.Common.Models.FmpClient;

public record FmpInstitutional13FPerformanceData(
    string Cik,
    long PortfolioSize,
    int PositionsCount,
    decimal? AverageHoldingPeriodQuarters,
    decimal? Turnover,
    decimal? Performance1Year,
    decimal? Performance3Year,
    decimal? Performance5Year,
    decimal? PerformanceSinceInception,
    decimal? PerfVsSpy1Year,
    decimal? PerfVsSpy3Year,
    decimal? PerfVsSpy5Year,
    decimal? PerfVsSpySinceInception,
    DateTime? LastFilingDate,
    string? LastQuarter
);
