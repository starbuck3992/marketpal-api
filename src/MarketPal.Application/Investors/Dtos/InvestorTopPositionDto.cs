namespace MarketPal.Application.Investors.Dtos;

/// <summary>One of an investor's largest holdings (by weight, latest quarter) — list-card chips.</summary>
public record InvestorTopPositionDto(
    string? Ticker,
    string NameOfIssuer,
    string? LogoUrl,
    decimal WeightPct);
