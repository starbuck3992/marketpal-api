using MarketPal.Domain.Common;

namespace MarketPal.Domain.Dashboard;

/// <summary>
/// Records that a user has marked a dashboard item as read. Presence of a row = read; absence = unread.
/// Generic over dashboard section via <see cref="ItemType"/> + <see cref="ItemId"/> (the underlying
/// row's id, e.g. an EarningsCalendar.Id or InsiderTrade.Id), so future sections reuse this one table.
/// Loose-coupled — there is no FK to the event tables because ItemId is polymorphic across sections;
/// a deleted source row may leave a harmless dangling marker (never surfaced, pruned only if needed).
/// </summary>
public class DashboardRead : BaseEntity
{
    public Guid UserId { get; set; }
    public required string ItemType { get; set; } // DashboardItemTypes: "Earnings" | "Insider" | "Filing"
    public Guid ItemId { get; set; }
}
