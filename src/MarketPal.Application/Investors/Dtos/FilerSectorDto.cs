namespace MarketPal.Application.Investors.Dtos;

public record FilerSectorDto(
    string IndustryTitle,
    decimal Weight,
    decimal LastWeight,
    decimal ChangeInWeight,
    decimal? Performance);
