namespace MarketPal.Application.Common;

/// <summary>
/// Canonical <see cref="MarketPal.Domain.Ai.AiSummary.SummaryType"/> values. Use these constants
/// instead of string literals so types stay consistent across handlers and analytics.
/// </summary>
public static class AiSummaryTypes
{
    public const string Earnings = "Earnings";
    public const string Insider = "Insider";
}
