namespace MarketPal.Application.Dashboard.Dtos;

/// <summary>
/// One earnings event for a dashboard-source company (portfolio or a watchlist). `Id` is the
/// earnings row id — pass it to the AI summary endpoints (`/ai/earnings/{id}/summary`); use a
/// freshly-fetched id. Surprise % = how far the actual beat (+) / missed (−) the estimate.
/// </summary>
public record DashboardEarningsDto(
    Guid Id,
    Guid StockId,
    string Ticker,
    string CompanyName,
    DateOnly Date,
    string? AnnouncementTime,
    bool Reported,
    decimal? EpsActual,
    decimal? EpsEstimated,
    decimal? EpsSurprisePct,
    decimal? RevenueActual,
    decimal? RevenueEstimated,
    decimal? RevenueSurprisePct,
    bool AiSummaryAvailable,
    bool AiSummaryUnlocked);
