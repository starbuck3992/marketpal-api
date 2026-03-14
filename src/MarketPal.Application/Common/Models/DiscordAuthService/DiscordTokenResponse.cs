namespace MarketPal.Application.Common.Models.DiscordAuthService;

public record DiscordTokenResponse(string AccessToken, string TokenType, int ExpiresIn, string RefreshToken, string Scope);