namespace MarketPal.Application.Investors.Dtos;

public record StockInvestorsHistoryPointDto(
    int Year,
    int Quarter,
    string Label,
    int HoldersCount,
    decimal TotalShares,
    decimal TotalValueUsd,
    decimal? PctHeldByInstitutions);
