using MarketPal.Domain.Common;
using MarketPal.Domain.Market;

namespace MarketPal.Domain.Watchlist;

public class WatchlistStock : BaseEntity
{
    public Guid WatchlistId { get; set; }
    public Guid StockId { get; set; }

    // Navigation
    public Watchlist Watchlist { get; set; } = null!;
    public Stock Stock { get; set; } = null!;
}
