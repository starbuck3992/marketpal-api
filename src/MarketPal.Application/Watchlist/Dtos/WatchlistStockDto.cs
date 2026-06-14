namespace MarketPal.Application.Watchlist.Dtos;

public record WatchlistStockDto(
    string Ticker,
    decimal? SellTarget,
    decimal? BuyTarget,
    string? Note,
    string? Reason);
