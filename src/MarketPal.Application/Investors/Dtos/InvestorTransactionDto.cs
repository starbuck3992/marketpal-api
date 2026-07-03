namespace MarketPal.Application.Investors.Dtos;

/// <summary>
/// A single portfolio-level transaction (one changed holding in one quarter),
/// flattened across every stock the filer has ever reported. Powers the
/// investor-detail "Activity" feed.
/// </summary>
public record InvestorTransactionDto(
    Guid? StockId,
    string? Ticker,
    string? Symbol,
    string NameOfIssuer,
    string? LogoUrl,
    int Year,
    int Quarter,
    string Label,
    string? Action,
    decimal? SharesDelta,
    decimal Shares,
    decimal WeightPct,
    decimal? ChangeInWeightPct,
    decimal ValueUsd,
    bool? IsNew,
    bool? IsSoldOut,
    string PutCallShare);
