namespace MarketPal.Application.Notable.Dtos;

public record SectorDto(
    string IndustryTitle,
    string? IndustryTitleCs,
    decimal Weight,
    decimal? LastWeight,
    decimal? ChangeInWeight,
    decimal? Performance
);
