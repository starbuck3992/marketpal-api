namespace MarketPal.Application.Portfolio.Dtos;

public record PortfolioHoldingDto(
    string Ticker,
    string CompanyName,
    string? LogoUrl);
