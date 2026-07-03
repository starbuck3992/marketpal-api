using MarketPal.Domain.Common;
using MarketPal.Domain.Market;

namespace MarketPal.Domain.Investors;

/// <summary>
/// FMP's all-institutions aggregate for one stock in one quarter — the true
/// "held by institutions" figures (vs. the curated-set percentages elsewhere).
/// Lazily imported together with <see cref="StockHolder"/> rows.
/// </summary>
public class StockPositionsSummary : BaseEntity
{
    public required string Symbol { get; set; }
    public Guid? StockId { get; set; }
    public Stock? Stock { get; set; }

    public int Year { get; set; }
    public int Quarter { get; set; }

    public int? InvestorsHolding { get; set; }
    public int? InvestorsHoldingChange { get; set; }
    public decimal? NumberOf13FShares { get; set; }
    public decimal? TotalInvested { get; set; }
    public decimal? OwnershipPercent { get; set; }

    public int? NewPositions { get; set; }
    public int? IncreasedPositions { get; set; }
    public int? ClosedPositions { get; set; }
    public int? ReducedPositions { get; set; }

    public decimal? TotalCalls { get; set; }
    public decimal? TotalPuts { get; set; }
    public decimal? PutCallRatio { get; set; }
}
