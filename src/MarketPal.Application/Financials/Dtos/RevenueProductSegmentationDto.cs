namespace MarketPal.Application.Financials.Dtos;

public record RevenueProductSegmentationDto(
    DateOnly Date,
    string Period,
    int FiscalYear,
    string? ReportedCurrency,
    Dictionary<string, decimal> Segments);
