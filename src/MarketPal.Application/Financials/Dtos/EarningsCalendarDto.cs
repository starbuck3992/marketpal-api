namespace MarketPal.Application.Financials.Dtos;

public record EarningsCalendarDto(
    string Ticker,
    string StockName,
    DateOnly Date,
    decimal? EpsActual,
    decimal? EpsEstimated,
    decimal? RevenueActual,
    decimal? RevenueEstimated,
    string? AnnouncementTime);
