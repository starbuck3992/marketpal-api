namespace MarketPal.Application.Common.Models;

public record StockSearchResultDto(
    Guid Id,
    string Ticker,
    string Name,
    string? LogoUrl,
    string Exchange,
    string Sector);