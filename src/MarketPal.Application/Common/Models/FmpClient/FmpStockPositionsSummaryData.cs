namespace MarketPal.Application.Common.Models.FmpClient;

/// <summary>FMP's all-institutions aggregate for one stock in one quarter.</summary>
public record FmpStockPositionsSummaryData(
    string Symbol,
    int? InvestorsHolding,
    int? InvestorsHoldingChange,
    decimal? NumberOf13FShares,
    decimal? TotalInvested,
    decimal? OwnershipPercent,
    int? NewPositions,
    int? IncreasedPositions,
    int? ClosedPositions,
    int? ReducedPositions,
    decimal? TotalCalls,
    decimal? TotalPuts,
    decimal? PutCallRatio
);
