namespace MarketPal.Application.Common;

/// <summary>
/// Canonical <see cref="MarketPal.Domain.Ai.AiSummary.SummaryType"/> values. Use these constants
/// instead of string literals so types stay consistent across handlers and analytics.
/// </summary>
public static class AiSummaryTypes
{
    public const string Earnings = "Earnings";
    public const string Insider = "Insider";

    /// <summary>The canonical TargetKey for an earnings summary — the event's stable natural key.</summary>
    public static string EarningsTargetKey(Guid stockId, DateOnly date) => $"{stockId}:{date:yyyy-MM-dd}";
}
