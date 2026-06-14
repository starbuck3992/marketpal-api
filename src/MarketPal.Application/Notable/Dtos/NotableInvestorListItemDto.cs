namespace MarketPal.Application.Notable.Dtos;

public record NotableInvestorListItemDto(
    Guid Id,
    string Slug,
    string Name,
    string FundName,
    string Style,
    string? StyleLabel,
    string? AvatarColor,
    long? PortfolioSize,
    int? PositionsCount,
    decimal? Performance1Year,
    string? LastQuarter
);
