namespace MarketPal.Application.Investors.Dtos;

public record FilerHoldingTransactionDto(
    int Year,
    int Quarter,
    decimal Shares,
    decimal? SharesDelta,
    string? Action,
    decimal ValueUsd,
    decimal WeightPct,
    decimal? ReportedPrice);
