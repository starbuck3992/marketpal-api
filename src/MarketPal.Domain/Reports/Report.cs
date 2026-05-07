using MarketPal.Domain.Auth;
using MarketPal.Domain.Common;

namespace MarketPal.Domain.Reports;

public class Report : BaseEntity
{
    public Guid UserId { get; set; }
    public required string Type { get; set; }
    public Guid? WatchlistId { get; set; }
    public required DateOnly PeriodStart { get; set; }
    public required DateOnly PeriodEnd { get; set; }
    public required string Content { get; set; }       // jsonb — typed payload by Type

    // Navigation
    public User User { get; set; } = null!;
    public Watchlist.Watchlist? Watchlist { get; set; }
}
