namespace MarketPal.Application.Investors.Dtos;

public record InvestorListItemDto(
    string Slug,
    string Kind,
    string DisplayName,
    string FilerName,
    string? Style,
    string? StyleLabel,
    decimal? AssetsUnderManagement,
    int? PositionsCount,
    decimal? Performance1Year,
    string? LastQuarter);
