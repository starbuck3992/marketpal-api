namespace MarketPal.Application.Common.Models.FmpClient;

public record FmpEarningsCalendarData(
    string Symbol,
    DateOnly Date,
    decimal? EpsActual,
    decimal? EpsEstimated,
    decimal? RevenueActual,
    decimal? RevenueEstimated,
    string? AnnouncementTime,
    DateOnly? LastUpdated);
