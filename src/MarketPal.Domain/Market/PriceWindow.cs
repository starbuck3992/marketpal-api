namespace MarketPal.Domain.Market;

/// <summary>
/// Granularity of a HistoricalPrice point. Stored as a string in the DB
/// (see HistoricalPriceConfiguration) so values stay readable and reordering the enum
/// can't corrupt existing rows. Daily is ingested today; Weekly and Monthly are reserved.
/// </summary>
public enum PriceWindow
{
    Daily,
    Weekly,
    Monthly
}
