namespace MarketPal.Application.Investors.Dtos;

public record StockAllInvestorPositionDto(
    string Cik,
    string InvestorName,
    // Non-null Slug/Kind/DisplayName = a curated investor with a profile page the
    // FE can link to; null = plain holder row. (Deliberately no "tracked" flag —
    // that word is reserved for the future per-user followed-investors feature.)
    string? Slug,
    string? Kind,
    string? DisplayName,
    decimal Shares,
    decimal? SharesDelta,
    decimal ValueUsd,
    decimal? WeightPct,
    decimal? ChangeInWeightPct,
    bool? IsNew,
    bool? IsSoldOut,
    decimal? OwnershipPct,
    decimal? AvgPricePaid,
    decimal? QuarterEndPrice,
    string PutCallShare);
