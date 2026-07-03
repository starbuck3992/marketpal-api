namespace MarketPal.Application.Common;

/// <summary>
/// Shares → percent-of-company math shared by the stock-investors endpoints.
/// </summary>
public static class OwnershipCalculator
{
    /// <summary>
    /// Percentage (0–100) of the company the given share count represents.
    /// Null when shares outstanding is unknown or non-positive.
    /// </summary>
    public static decimal? Pct(decimal shares, decimal? sharesOutstanding)
    {
        if (sharesOutstanding is not > 0) return null;
        return Math.Round(shares / sharesOutstanding.Value * 100m, 4);
    }
}
