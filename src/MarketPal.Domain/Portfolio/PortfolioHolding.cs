using MarketPal.Domain.Common;
using MarketPal.Domain.Market;

namespace MarketPal.Domain.Portfolio;

/// <summary>
/// A single stock the user owns. There is one implicit portfolio per user — the set of their
/// holdings — so holdings are keyed directly by (UserId, StockId) with no parent entity.
/// Quantity / cost-basis can be added here later; v1 is tickers only.
/// </summary>
public class PortfolioHolding : BaseEntity
{
    public Guid UserId { get; set; }
    public Guid StockId { get; set; }

    // Navigation
    public Stock Stock { get; set; } = null!;
}
