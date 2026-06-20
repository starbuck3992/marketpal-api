namespace MarketPal.Application.Portfolio.Dtos;

/// <summary>
/// One earnings event for a portfolio company. `StockId` + `Date` identify the event for the
/// AI summary endpoints. Surprise % = how far the actual beat (+) / missed (−) the estimate.
/// </summary>
public record PortfolioEarningsDto(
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
