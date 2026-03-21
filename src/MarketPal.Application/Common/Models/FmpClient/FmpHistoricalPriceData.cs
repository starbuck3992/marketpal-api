namespace MarketPal.Application.Common.Models.FmpClient;

public record FmpHistoricalPriceData(
    DateOnly Date,
    decimal Price,
    long Volume);
