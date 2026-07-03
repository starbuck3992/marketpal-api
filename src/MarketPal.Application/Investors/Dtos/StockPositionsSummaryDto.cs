namespace MarketPal.Application.Investors.Dtos;

/// <summary>All-institutions aggregate — unlike the curated-set percentages, this covers every 13F filer.</summary>
public record StockPositionsSummaryDto(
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
    decimal? PutCallRatio);
