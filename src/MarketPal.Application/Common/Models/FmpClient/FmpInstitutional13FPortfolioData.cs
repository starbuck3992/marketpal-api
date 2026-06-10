namespace MarketPal.Application.Common.Models.FmpClient;

public record FmpInstitutional13FPortfolioData(
    string Cik,
    int Year,
    int Quarter,
    List<FmpInstitutional13FPortfolioPositionData> Positions
);
