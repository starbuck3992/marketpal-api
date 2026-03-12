namespace MarketPal.Application.Common.Models.FmpClient;

public record FmpRevenueGeographicSegmentationData(
    string Symbol,
    int FiscalYear,
    string Period,
    string? ReportedCurrency,
    DateOnly Date,
    Dictionary<string, decimal> Data);
