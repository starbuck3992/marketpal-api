namespace MarketPal.Application.Notable.Dtos;

public record NotableInvestorDetailDto(
    Guid Id,
    string Slug,
    string Name,
    string FundName,
    string Style,
    string? StyleLabel,
    string? Bio,
    string? BioCs,
    string? AvatarColor,
    InvestorPerformanceDto? Performance,
    PortfolioSnapshotDto? LatestSnapshot
);
