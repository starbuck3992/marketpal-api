namespace MarketPal.Application.Financials.Dtos;

public record HistoricalPriceDto(
    DateOnly Date,
    decimal Price,
    long Volume);
