namespace MarketPal.Application.Common.Models.FmpClient;

public record FmpSymbolChangeItemData(
    DateOnly Date,
    string Name,
    string OldSymbol,
    string NewSymbol);
