namespace MarketPal.Application.Common.Models.FmpClient;

public record FmpInstitutional13FSectorData(
    string Cik,
    int Year,
    int Quarter,
    string IndustryTitle,
    decimal Weight,
    decimal LastWeight,
    decimal ChangeInWeight,
    decimal? Performance
);
