using MarketPal.Domain.Common;

namespace MarketPal.Domain.Auth;

public class User : BaseEntity
{
    public required string DiscordId { get; set; }
    public required string Username { get; set; }
    public string? GlobalName { get; set; }
    public string? Avatar { get; set; }
    public bool PatreonMember { get; set; }
    public DateTime? LastLoginAt { get; set; }

    public int TokenBalance { get; set; }
    public DateTime? LastTokenGrantAt { get; set; }
    public DateTime? NextTokenGrantAt { get; set; }
    public EntitlementSource EntitlementSource { get; set; } = EntitlementSource.None;
}
