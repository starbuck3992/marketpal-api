using MarketPal.Domain.Common;
using MarketPal.Domain.Market;

namespace MarketPal.Domain.Investors;

/// <summary>
/// One institutional holder of a stock in one quarter — the ALL-institutions reverse
/// view (~thousands of filers per large cap), lazily imported from FMP per
/// (symbol, quarter) on first request. Distinct from FilerHolding, which covers only
/// the curated filers' portfolios. Tracked-investor linkage happens at read time by
/// CIK, so rows carry no FK to filers.
/// </summary>
public class StockHolder : BaseEntity
{
    public required string Symbol { get; set; }
    public Guid? StockId { get; set; }
    public Stock? Stock { get; set; }

    public int Year { get; set; }
    public int Quarter { get; set; }

    public required string Cik { get; set; }
    public required string InvestorName { get; set; }

    public required string Cusip { get; set; }
    public required string PutCallShare { get; set; }

    public decimal Shares { get; set; }
    public decimal? SharesDelta { get; set; }
    public decimal ValueUsd { get; set; }

    /// <summary>Position weight within the holder's own portfolio (0–100).</summary>
    public decimal? WeightPct { get; set; }
    public decimal? ChangeInWeightPct { get; set; }

    public bool? IsNew { get; set; }
    public bool? IsSoldOut { get; set; }
    public decimal? OwnershipPct { get; set; }
    public decimal? AvgPricePaid { get; set; }
    public decimal? QuarterEndPrice { get; set; }
}
