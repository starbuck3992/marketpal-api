namespace MarketPal.Domain.Market;

/// <summary>
/// What kind of instrument a Stock row represents. Stored as a string in the DB
/// (see StockConfiguration) so values stay readable and reordering the enum can't
/// corrupt existing rows.
/// </summary>
/// <remarks>
/// Equities — and ETFs, for now — are Stock. Index covers benchmark index levels
/// (e.g. ^SP500TR) that we ingest for price history but which are not tradeable
/// holdings, so they are excluded from equity-facing surfaces (search,
/// portfolio/watchlist add). Etf is reserved for a future ETF-onboarding change.
/// </remarks>
public enum AssetType
{
    Stock,
    Etf,
    Index
}
