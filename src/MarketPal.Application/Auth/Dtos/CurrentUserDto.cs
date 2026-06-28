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
    string Language);
