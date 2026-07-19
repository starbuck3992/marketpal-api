using MarketPal.Application.Common.Models;

namespace MarketPal.Application.Common.Interfaces;

/// <summary>
/// Sends Discord direct messages via the MarketPal bot (distinct from <see cref="IDiscordAuthService"/>,
/// which only does OAuth login). Never throws for delivery problems — failures come back as a typed
/// <see cref="DeliveryAttempt"/>. Closed DMs / unknown users are permanent failures; rate limits transient.
/// </summary>
public interface IDiscordNotifier
{
    Task<DeliveryAttempt> SendDirectMessageAsync(
        string discordUserId, DiscordDmMessage message, CancellationToken ct = default);
}
