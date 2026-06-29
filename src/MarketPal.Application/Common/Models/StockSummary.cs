namespace MarketPal.Application.Common.Models;

public record StockSummary(
    Guid Id,
    string Ticker,
    string Name,
    string? Sector,
    string? Industry,
    string? LogoUrl,
    decimal? CurrentPrice);
