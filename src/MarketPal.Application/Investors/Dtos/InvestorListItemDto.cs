namespace MarketPal.Application.Investors.Dtos;

public record InvestorListItemDto(
    string Slug,
    string Kind,
    string DisplayName,
    string FilerName,
    string? Style,
    string? StyleLabel,
    string? PhotoUrl,
    decimal? AssetsUnderManagement,
    int? PositionsCount,
    decimal? Performance1Year,
    string? LastQuarter,
    decimal? PortfolioValueUsd,
    decimal? ChangeQoQPct,
    decimal? ChangeYoYPct,
    decimal? PerfVsSpySinceInception,
    decimal? TrackRecordYears,
    IReadOnlyList<InvestorTopPositionDto> TopPositions);
