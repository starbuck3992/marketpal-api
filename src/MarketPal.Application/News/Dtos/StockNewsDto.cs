namespace MarketPal.Application.News.Dtos;

public record StockNewsDto(
    string Title,
    string Url,
    DateTime PublishedDate,
    string Publisher,
    string Site,
    string? Text,
    string? Image);
