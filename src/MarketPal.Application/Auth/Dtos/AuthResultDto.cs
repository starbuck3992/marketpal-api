namespace MarketPal.Application.Auth.Dtos;

public record AuthResultDto(
    Guid Id,
    string? DiscordId,
    string? Email,
    string Username,
    string? GlobalName,
    string? AvatarUrl,
    bool PatreonMember);
