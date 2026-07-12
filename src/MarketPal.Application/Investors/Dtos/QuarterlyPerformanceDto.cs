namespace MarketPal.Application.Investors.Dtos;

/// <summary>
/// Per-quarter (non-cumulative) investor returns vs the S&amp;P 500 — the bar-chart
/// companion to the cumulative <see cref="PerformanceSeriesDto"/>. Oldest first.
/// </summary>
public record QuarterlyPerformanceDto(IReadOnlyList<QuarterlyPerformancePointDto> Points);

public record QuarterlyPerformancePointDto(
    int Year,
    int Quarter,
    string Label,
    decimal ReturnPct,
    decimal SpyReturnPct);
