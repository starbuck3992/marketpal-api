namespace MarketPal.Domain.Watchlist;

/// <summary>
/// Why a stock sits in a watchlist — the user's intent for it.
/// Stored as a string in the DB (see WatchlistStockConfiguration) so values
/// stay readable and reordering the enum can't corrupt existing rows.
/// </summary>
public enum WatchlistReason
{
    Buy,    // no position yet — watching for an entry point
    Sell,   // holding — watching for an exit
    Hold,   // own it, no action planned — just tracking
    Watch   // no position, general interest / research
}
