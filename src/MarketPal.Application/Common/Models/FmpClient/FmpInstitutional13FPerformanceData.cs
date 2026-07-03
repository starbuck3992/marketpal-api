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
    // One entry per reported quarter (FMP returns the full history; the scalars
    // above come from the latest row). Date is the quarter-end date.
    List<FmpInstitutional13FPerformancePointData> Points
);

public record FmpInstitutional13FPerformancePointData(
    DateOnly Date,
    decimal? ReturnPct,
    decimal? VsSpyPct,
    decimal? MarketValue
);
