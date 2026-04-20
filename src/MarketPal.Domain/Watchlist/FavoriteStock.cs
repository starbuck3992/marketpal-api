using MarketPal.Domain.Auth;
using MarketPal.Domain.Common;
using MarketPal.Domain.Market;

namespace MarketPal.Domain.Watchlist;

public class FavoriteStock : BaseEntity
{
    public Guid UserId { get; set; }
    public Guid StockId { get; set; }

    // Navigation
    public User User { get; set; } = null!;
    public Stock Stock { get; set; } = null!;
}
