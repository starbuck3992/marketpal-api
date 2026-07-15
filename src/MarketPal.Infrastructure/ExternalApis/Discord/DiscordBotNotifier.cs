using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Common.Models;
using Microsoft.Extensions.Configuration;

namespace MarketPal.Infrastructure.ExternalApis.Discord;

/// <summary>
/// Sends Discord DMs as the MarketPal bot: create (or reuse) the DM channel for the user, then post
/// one embed. Separate client from <see cref="DiscordAuthService"/> — that one authenticates as the
/// OAuth app with per-request user tokens; this one authenticates as the bot.
/// Failure mapping: 403/404/400 (DMs closed, unknown/invalid user) = permanent; 429/5xx = transient;
/// 401 (bad/missing bot token) = transient on purpose — fires stay Pending until ops fixes the token.
/// Error strings carry only HTTP statuses, never user ids or message content (no-PII rule).
/// </summary>
public class DiscordBotNotifier : IDiscordNotifier
{
    private const int EmbedColor = 0x534AB7; // MarketPal purple

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly HttpClient _httpClient;
    private readonly string? _dmOverrideRecipientId;

    public DiscordBotNotifier(HttpClient httpClient, IConfiguration configuration)
    {
        var botToken = configuration["Discord:BotToken"]
                       ?? throw new InvalidOperationException("Discord:BotToken is not configured.");

        // Dev/test safety net: when set, every DM is redirected to this Discord account instead of the
        // real recipient. Honored ONLY in the Development environment; if it leaks into any other
        // environment (e.g. a stray Discord__DmOverrideRecipientId env var) we fail fast rather than
        // silently misroute every user's alerts to one inbox.
        var environment = configuration["DOTNET_ENVIRONMENT"] ?? configuration["ASPNETCORE_ENVIRONMENT"];
        var isDevelopment = string.Equals(environment, "Development", StringComparison.OrdinalIgnoreCase);
        var dmOverride = configuration["Discord:DmOverrideRecipientId"];
        if (!string.IsNullOrEmpty(dmOverride) && !isDevelopment)
            throw new InvalidOperationException(
                "Discord:DmOverrideRecipientId must not be set outside the Development environment — " +
                "it redirects every alert DM to one account.");
        _dmOverrideRecipientId = isDevelopment ? dmOverride : null;

        _httpClient = httpClient;
        _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bot", botToken);
    }

    public async Task<DeliveryAttempt> SendDirectMessageAsync(
        string discordUserId, DiscordDmMessage message, CancellationToken ct = default)
    {
        var recipientId = _dmOverrideRecipientId ?? discordUserId;

        try
        {
            // 1. Open (or fetch the existing) DM channel with the user.
            using var channelResponse = await _httpClient.PostAsJsonAsync(
                "/api/v10/users/@me/channels", new { recipient_id = recipientId }, JsonOptions, ct);

            if (!channelResponse.IsSuccessStatusCode)
                return MapFailure("Discord create-DM", channelResponse.StatusCode);

            await using var channelStream = await channelResponse.Content.ReadAsStreamAsync(ct);
            using var channelJson = await JsonDocument.ParseAsync(channelStream, cancellationToken: ct);
            if (!channelJson.RootElement.TryGetProperty("id", out var idProp)
                || idProp.ValueKind != JsonValueKind.String
                || string.IsNullOrEmpty(idProp.GetString()))
                return DeliveryAttempt.Permanent("Discord create-DM: no channel id in response");
            var channelId = idProp.GetString();

            // 2. Send the embed into the DM channel.
            var payload = new
            {
                embeds = new[]
                {
                    new
                    {
                        title = message.Title,
                        description = message.Description,
                        color = EmbedColor,
                        fields = message.Fields
                            .Select(f => new { name = f.Name, value = f.Value, inline = false })
                            .ToArray()
                    }
                }
            };

            using var sendResponse = await _httpClient.PostAsJsonAsync(
                $"/api/v10/channels/{channelId}/messages", payload, JsonOptions, ct);

            return sendResponse.IsSuccessStatusCode
                ? DeliveryAttempt.Ok
                : MapFailure("Discord send", sendResponse.StatusCode);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            return DeliveryAttempt.Transient($"Discord request failed: {ex.GetType().Name}");
        }
    }

    private static DeliveryAttempt MapFailure(string step, HttpStatusCode statusCode)
    {
        var status = (int)statusCode;

        // 403 = user's DMs are closed (or bot blocked); 404/400 = unknown/invalid recipient — retrying won't help.
        if (statusCode is HttpStatusCode.Forbidden or HttpStatusCode.NotFound or HttpStatusCode.BadRequest)
            return DeliveryAttempt.Permanent($"{step} HTTP {status}");

        // 429 = rate limited: transient, but flagged so the drain stops hitting Discord for the rest of the run.
        if (statusCode == HttpStatusCode.TooManyRequests)
            return DeliveryAttempt.RateLimit($"{step} HTTP {status}");

        // 5xx / 401 (token misconfigured — deliver once ops fixes it) → retry later.
        return DeliveryAttempt.Transient($"{step} HTTP {status}");
    }
}
