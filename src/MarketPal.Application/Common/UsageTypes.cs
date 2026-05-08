namespace MarketPal.Application.Common;

/// <summary>
/// Canonical UsageType values for <see cref="MarketPal.Domain.Usage.UsageEvent"/>.
/// Use these constants instead of string literals so the values stay consistent
/// across handlers and analytics queries.
/// </summary>
public static class UsageTypes
{
    public const string GetStockById = "GetStockById";
}
