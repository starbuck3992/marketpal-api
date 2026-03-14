namespace MarketPal.Application.Common.Models.FmpClient;

public record FmpRevenueProductSegmentationData(
    string Symbol,
    int FiscalYear,
    string Period,
    string? ReportedCurrency,
    DateOnly Date,
    Dictionary<string, decimal> Data);
