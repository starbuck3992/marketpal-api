namespace MarketPal.Application.Investors.Dtos;

public record InvestorRefDto(
    string Slug,
    string Kind,
    string DisplayName,
    string FilerName);
