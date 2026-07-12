namespace MarketPal.Application.Common;

/// <summary>
/// Canonical <see cref="MarketPal.Domain.Dashboard.DashboardRead.ItemType"/> values — the dashboard
/// sections that support per-user read state. Use these constants instead of string literals so the
/// section discriminator stays consistent across handlers.
/// </summary>
public static class DashboardItemTypes
{
    public const string Earnings = "Earnings";
    public const string Insider = "Insider";
    public const string Filing = "Filing";
}
