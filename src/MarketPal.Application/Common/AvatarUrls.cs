namespace MarketPal.Application.Common;

/// <summary>
/// Builds external avatar URLs. Centralized so every auth handler that returns a user DTO
/// produces the same URL shape from a Discord id + avatar hash.
/// </summary>
public static class AvatarUrls
{
    /// <summary>
    /// Discord CDN avatar URL, or null when the user has no Discord id or no avatar hash.
    /// </summary>
    public static string? Discord(string? discordId, string? avatar) =>
        discordId is not null && avatar is not null
            ? $"https://cdn.discordapp.com/avatars/{discordId}/{avatar}.png"
            : null;
}
