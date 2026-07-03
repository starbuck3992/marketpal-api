namespace MarketPal.Application.Investors.Dtos;

public record StockInvestorPositionDto(
    string Slug,
    string Kind,
    string DisplayName,
    string FilerName,
    string? Style,
    string? StyleLabel,
    decimal Shares,
    decimal ValueUsd,
    decimal WeightPct,
    decimal? SharesDelta,
    string? Action,
    bool? IsNew,
    bool? IsSoldOut,
    string? FirstAddedQuarter,
    decimal? OwnershipPct);
