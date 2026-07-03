namespace MarketPal.Application.Investors.Dtos;

public record StockAllInvestorPositionDto(
    string Cik,
    string InvestorName,
    // True when this holder is one of the curated investors; Slug/Kind/DisplayName
    // then link to the investor detail (null otherwise).
    bool IsTracked,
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
