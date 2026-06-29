using MarketPal.Domain.Common;

namespace MarketPal.Domain.Auth;

public class User : BaseEntity
{
    public string? DiscordId { get; set; }
    public string? Email { get; set; }
    public string? PasswordHash { get; set; }
    public required string Username { get; set; }
    public string? GlobalName { get; set; }
    public string? Avatar { get; set; }
    public bool PatreonMember { get; set; }
    public DateTime? LastLoginAt { get; set; }

    public int TokenBalance { get; set; }
    public DateTime? LastTokenGrantAt { get; set; }
    public DateTime? NextTokenGrantAt { get; set; }
    public EntitlementSource EntitlementSource { get; set; } = EntitlementSource.None;

    /// <summary>
    /// UI/content language (locale code, e.g. "en" or "cs"). Drives which language of AI summaries and
    /// company descriptions is served. Defaults to Czech; see <see cref="UserLanguages"/>.
    /// </summary>
    public string Language { get; set; } = UserLanguages.Default;
}
