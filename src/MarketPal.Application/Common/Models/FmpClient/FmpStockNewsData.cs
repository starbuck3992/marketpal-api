namespace MarketPal.Application.Common.Models.FmpClient;

public record FmpStockNewsData(
    string Symbol,
    DateTime PublishedDate,
    string Publisher,
    string Title,
    string? Image,
    string Site,
    string? Text,
    string Url);
