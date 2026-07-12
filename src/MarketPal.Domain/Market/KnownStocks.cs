namespace MarketPal.Domain.Market;

/// <summary>
/// Fixed identifiers for well-known Stock rows seeded via EF Core HasData (rather than
/// the FMP import) and referenced directly by ingest jobs.
/// </summary>
public static class KnownStocks
{
    /// <summary>FMP ticker for the S&amp;P 500 Total Return index.</summary>
    public const string Sp500TrTicker = "^SP500TR";

    /// <summary>Stable primary key of the seeded S&amp;P 500 (Total Return) row (AssetType = Index).</summary>
    public static readonly Guid Sp500TrId = new("5e500000-0000-4000-8000-000000000001");
}
