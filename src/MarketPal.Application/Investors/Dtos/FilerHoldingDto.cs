namespace MarketPal.Application.Investors.Dtos;

public record FilerHoldingDto(
    Guid? StockId,
    string? Ticker,
    string? Symbol,
    // Immutable per-holding key — the FE passes this to open the detail accordion, so even
    // an unlinked / symbol-less holding (StockId null) still resolves its transactions.
    string Cusip,
    string NameOfIssuer,
    string? LogoUrl,
    string? Industry,
    string? Sector,
    decimal? CurrentPrice,
    decimal Shares,
    decimal SnapshotValueUsd,
    decimal? CurrentValueUsd,
    decimal WeightPct,
    decimal? LastWeightPct,
    decimal? ChangeInWeightPct,
    decimal? AvgPricePaid,
    decimal? PerformanceVsAvgBuy,
    decimal? ReportedPrice,
    decimal? YearLow,
    decimal? YearHigh,
    decimal? OwnershipPct,
    decimal? ChangeInOwnershipPct,
    decimal? SharesDelta,
    string? Action,
    bool? IsNew,
    bool? IsSoldOut,
    string? FirstAddedQuarter,
    int? HoldingPeriodQuarters,
    string PutCallShare);
