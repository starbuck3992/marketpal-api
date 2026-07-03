namespace MarketPal.Application.Investors.Dtos;

/// <summary>
/// Institutional ownership trend for one stock — one point per (year, quarter),
/// aggregated over the tracked (active + featured) filers. Chronological, oldest first.
/// </summary>
public record StockInvestorsHistoryDto(
    string Ticker,
    IReadOnlyList<StockInvestorsHistoryPointDto> Points);
