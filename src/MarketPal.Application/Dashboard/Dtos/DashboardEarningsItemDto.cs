namespace MarketPal.Application.Dashboard.Dtos;

/// <summary>
/// Slim earnings item for the dashboard "what's worth attention" strip — just enough to render a
/// row and link to the full earnings/summary view.
/// </summary>
public record DashboardEarningsItemDto(
    Guid Id,
    Guid StockId,
    string Ticker,
    DateOnly Date,
    decimal? EpsSurprisePct,
    decimal? RevenueSurprisePct,
    bool AiSummaryAvailable,
    bool IsRead);
