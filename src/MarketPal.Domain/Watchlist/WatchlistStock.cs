using MarketPal.Domain.Common;
using MarketPal.Domain.Market;

namespace MarketPal.Domain.Watchlist;

public class WatchlistStock : BaseEntity
{
    public Guid WatchlistId { get; set; }
    public Guid StockId { get; set; }

    // User-entered metadata — all optional
    public decimal? SellTarget { get; set; }   // price the user would sell at
    public decimal? BuyTarget { get; set; }    // price the user would buy at
    public string? Note { get; set; }
    public WatchlistReason? Reason { get; set; }

    // Navigation
    public Watchlist Watchlist { get; set; } = null!;
    public Stock Stock { get; set; } = null!;
}
