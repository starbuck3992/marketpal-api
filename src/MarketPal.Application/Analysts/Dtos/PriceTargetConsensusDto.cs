namespace MarketPal.Application.Analysts.Dtos;

public record PriceTargetConsensusDto(
    decimal TargetHigh,
    decimal TargetLow,
    decimal TargetConsensus);
