using MarketPal.Application.Auth.Dtos;
using MediatR;

namespace MarketPal.Application.Auth.Commands.LinkDiscord;

/// <summary>
/// Links a Discord account to an already-authenticated user (typically an email-only user) via the
/// same OAuth code flow as login. Never creates a user — that's
/// <see cref="DiscordLogin.DiscordLoginCommand"/>.
/// </summary>
public record LinkDiscordCommand(Guid UserId, string Code, string RedirectUri) : IRequest<LinkDiscordResult>;

public enum LinkDiscordOutcome
{
    Linked,
    UserNotFound,
    AlreadyHasDiscord,
    DiscordAlreadyUsed
}

public record LinkDiscordResult(LinkDiscordOutcome Outcome, AuthResultDto? User, string? Token);
