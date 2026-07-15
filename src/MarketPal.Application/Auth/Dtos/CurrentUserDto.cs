using System.Text.Json.Serialization;
using MarketPal.Domain.Billing;

namespace MarketPal.Application.Auth.Dtos;

public record CurrentUserDto(
    Guid Id,
    string? DiscordId,
    string? Email,
    string Username,
    string? GlobalName,
    string? AvatarUrl,
    bool PatreonMember,
    [property: JsonConverter(typeof(JsonStringEnumConverter))]
    SubscriptionPlan? Plan,
    string Language,
    // Max alerts this user can have ENABLED at once (by plan). The FE counts enabled alerts itself
    // from GET /alerts to show usage against this limit. 0 = no subscription (must upgrade to enable any).
    int AlertLimit);
