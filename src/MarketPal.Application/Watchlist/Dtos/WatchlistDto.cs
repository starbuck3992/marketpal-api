namespace MarketPal.Application.Watchlist.Dtos;

public record WatchlistDto(
    Guid Id,
    string Name,
    DateTime CreatedAt);
