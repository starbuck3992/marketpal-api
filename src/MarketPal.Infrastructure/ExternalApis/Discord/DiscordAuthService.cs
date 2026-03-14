using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Common.Models.DiscordAuthService;
using Microsoft.Extensions.Configuration;

namespace MarketPal.Infrastructure.ExternalApis.Discord;

public class DiscordAuthService(HttpClient httpClient, IConfiguration configuration) : IDiscordAuthService
{
    public async Task<DiscordTokenResponse> ExchangeCodeAsync(string code, string redirectUri, CancellationToken ct = default)
    {
        var content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["client_id"] = configuration["Discord:ClientId"]!,
            ["client_secret"] = configuration["Discord:ClientSecret"]!,
            ["grant_type"] = "authorization_code",
            ["code"] = code,
            ["redirect_uri"] = redirectUri
        });

        var response = await httpClient.PostAsync("/api/v10/oauth2/token", content, ct);
        response.EnsureSuccessStatusCode();

        var dto = await response.Content.ReadFromJsonAsync<DiscordTokenDto>(ct)
                  ?? throw new InvalidOperationException("Failed to deserialize Discord token response.");

        return new DiscordTokenResponse(dto.AccessToken, dto.TokenType, dto.ExpiresIn, dto.RefreshToken, dto.Scope);
    }

    public async Task<DiscordUserInfo> GetCurrentUserAsync(string accessToken, CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v10/users/@me");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        var response = await httpClient.SendAsync(request, ct);
        response.EnsureSuccessStatusCode();

        var dto = await response.Content.ReadFromJsonAsync<DiscordUserDto>(ct)
                  ?? throw new InvalidOperationException("Failed to deserialize Discord user response.");

        return new DiscordUserInfo(dto.Id, dto.Username, dto.GlobalName, dto.Avatar);
    }

    public async Task<DiscordGuildMember?> GetGuildMemberAsync(string accessToken, string guildId, CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/v10/users/@me/guilds/{guildId}/member");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        var response = await httpClient.SendAsync(request, ct);

        if (response.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.Forbidden)
            return null;

        response.EnsureSuccessStatusCode();

        var dto = await response.Content.ReadFromJsonAsync<DiscordGuildMemberDto>(ct)
                  ?? throw new InvalidOperationException("Failed to deserialize Discord guild member response.");

        return new DiscordGuildMember(dto.Roles);
    }

    // Internal DTOs for Discord API JSON deserialization
    private record DiscordTokenDto(
        [property: JsonPropertyName("access_token")] string AccessToken,
        [property: JsonPropertyName("token_type")] string TokenType,
        [property: JsonPropertyName("expires_in")] int ExpiresIn,
        [property: JsonPropertyName("refresh_token")] string RefreshToken,
        [property: JsonPropertyName("scope")] string Scope);

    private record DiscordUserDto(
        [property: JsonPropertyName("id")] string Id,
        [property: JsonPropertyName("username")] string Username,
        [property: JsonPropertyName("global_name")] string? GlobalName,
        [property: JsonPropertyName("avatar")] string? Avatar);

    private record DiscordGuildMemberDto(
        [property: JsonPropertyName("roles")] List<string> Roles);
}
