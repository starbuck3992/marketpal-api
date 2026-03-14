using MarketPal.Domain.Common;

namespace MarketPal.Domain.Auth;

public class User : BaseEntity
{
    public required string DiscordId { get; set; }
    public required string Username { get; set; }
    public string? GlobalName { get; set; }
    public string? Avatar { get; set; }
    public required string Tier { get; set; }
    public DateTime? LastLoginAt { get; set; }
}
