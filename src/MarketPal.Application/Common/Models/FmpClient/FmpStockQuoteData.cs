namespace MarketPal.Application.Common.Models.FmpClient;

public record FmpStockQuoteData(
    string Symbol,
    decimal Price,
    decimal Change,
    decimal ChangePct,
    decimal MarketCap,
    decimal? YearLow,
    decimal? YearHigh);
