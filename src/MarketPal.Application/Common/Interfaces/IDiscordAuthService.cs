using MarketPal.Application.Common.Models.DiscordAuthService;

namespace MarketPal.Application.Common.Interfaces;

public interface IDiscordAuthService
{
    Task<DiscordTokenResponse> ExchangeCodeAsync(string code, string redirectUri, CancellationToken ct = default);
    Task<DiscordUserInfo> GetCurrentUserAsync(string accessToken, CancellationToken ct = default);
    Task<DiscordGuildMember?> GetGuildMemberAsync(string accessToken, string guildId, CancellationToken ct = default);
}