namespace MarketPal.Application.Common.Models.FmpClient;

public record FmpPriceTargetConsensusData(
    decimal TargetHigh,
    decimal TargetLow,
    decimal TargetConsensus,
    decimal TargetMedian);
