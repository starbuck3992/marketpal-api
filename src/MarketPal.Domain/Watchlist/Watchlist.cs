using MarketPal.Domain.Auth;
using MarketPal.Domain.Common;

namespace MarketPal.Domain.Watchlist;

public class Watchlist : BaseEntity
{
    public Guid UserId { get; set; }
    public required string Name { get; set; }
    public bool AutoGenerateReport { get; set; }

    // Navigation
    public User User { get; set; } = null!;
    public List<WatchlistStock> WatchlistStocks { get; set; } = [];
}
