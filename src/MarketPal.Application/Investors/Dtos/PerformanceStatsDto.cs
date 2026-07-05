namespace MarketPal.Application.Investors.Dtos;

/// <summary>
/// "X of N curated investors beat the S&amp;P 500" per horizon — the honest headline
/// stat for the list page. <c>Total</c> counts only investors with data for that
/// horizon (newer filers lack 5Y/inception figures), so the denominators differ.
/// </summary>
public record PerformanceStatsDto(IReadOnlyList<PerformanceBeatStatDto> Horizons);

public record PerformanceBeatStatDto(
    string Period,       // "1Y" | "3Y" | "5Y" | "SinceInception"
    int Beating,         // investors with vs-S&P > 0 for the horizon
    int Total);          // investors with a value for the horizon
