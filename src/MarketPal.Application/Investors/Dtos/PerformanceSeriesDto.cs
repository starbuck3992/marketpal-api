namespace MarketPal.Application.Investors.Dtos;

/// <summary>Cumulative investor-vs-S&amp;P-500 return series, quarterly grain, oldest first.</summary>
public record PerformanceSeriesDto(IReadOnlyList<PerformanceSeriesPointDto> Points);

public record PerformanceSeriesPointDto(
    int Year,
    int Quarter,
    string Label,
    decimal CumulativeReturnPct,
    decimal SpyCumulativeReturnPct);
