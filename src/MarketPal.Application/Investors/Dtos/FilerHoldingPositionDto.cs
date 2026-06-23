namespace MarketPal.Application.Investors.Dtos;

public record FilerHoldingPositionDto(
    decimal Shares,
    decimal SnapshotValueUsd,
    decimal? CurrentValueUsd,
    decimal WeightPct,
    decimal? LastWeightPct,
    decimal? ChangeInWeightPct,
    decimal? AvgPricePaid,
    decimal? PerformanceVsAvgBuy,
    decimal? OwnershipPct,
    decimal? ChangeInOwnershipPct,
    decimal? SharesDelta,
    string? Action,
    bool? IsNew,
    bool? IsSoldOut,
    string? FirstAddedQuarter,
    int? HoldingPeriodQuarters,
    string PutCallShare);
