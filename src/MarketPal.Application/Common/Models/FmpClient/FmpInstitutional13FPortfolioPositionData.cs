namespace MarketPal.Application.Common.Models.FmpClient;

// ValueUsd is already converted from FMP's thousands-of-USD into whole USD.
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
