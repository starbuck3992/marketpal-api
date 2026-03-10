namespace MarketPal.Application.Common.Models.FmpClient;

public record FmpCompanyProfileData(
    string Symbol,
    string CompanyName,
    string Exchange,
    string ExchangeFullName,
    string Currency,
    string Sector,
    string Industry,
    string Country,
    string? Cik,
    string? Isin,
    string? Cusip,
    string? Image,
    bool IsEtf,
    bool IsAdr,
    bool IsFund,
    bool IsActivelyTrading,
    decimal Price,
    decimal Change,
    decimal ChangePercentage,
    decimal MarketCap,
    string? Description,
    string? Ceo,
    string? Website,
    int? FullTimeEmployees
);