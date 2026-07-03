namespace MarketPal.Application.Common.Models.FmpClient;

/// <summary>One institutional holder of a stock in one quarter (reverse 13F view, all filers).</summary>
public record FmpStockInstitutionalHolderData(
    string Cik,
    string InvestorName,
    string Cusip,
    string PutCallShare,
    decimal Shares,
    decimal? SharesDelta,
    decimal ValueUsd,
    decimal? WeightPct,
    decimal? ChangeInWeightPct,
    bool? IsNew,
    bool? IsSoldOut,
    decimal? OwnershipPct,
    decimal? AvgPricePaid,
    decimal? QuarterEndPrice
);
