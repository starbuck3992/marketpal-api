namespace MarketPal.Application.Notable.Dtos;

public record StockNotableInvestorPositionDto(
    string Slug,
    string Name,
    string FundName,
    string Style,
    string? StyleLabel,
    string? AvatarColor,
    long Shares,
    long ValueUsd,
    decimal WeightPct,
    decimal? ChangeQoQPct,
    bool? IsNew,
    bool? IsSoldOut,
    string? FirstAddedQuarter
);
