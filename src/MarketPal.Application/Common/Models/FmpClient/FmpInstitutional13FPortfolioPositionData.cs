namespace MarketPal.Application.Common.Models.FmpClient;

public record FmpInstitutional13FPortfolioPositionData(
    string Cusip,
    string? Symbol,
    string NameOfIssuer,
    long Shares,
    long ValueUsd,
    string? PutCallShare,
    decimal WeightPct,
    decimal? ChangeQoQPct,
    bool IsNew,
    bool IsSoldOut,
    string? FirstAddedQuarter
);
