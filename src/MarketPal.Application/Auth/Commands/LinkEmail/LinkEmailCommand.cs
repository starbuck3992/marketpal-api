using MarketPal.Application.Auth.Dtos;
using MediatR;

namespace MarketPal.Application.Auth.Commands.LinkEmail;

/// <summary>
/// Adds an email + password login to an already-authenticated account (typically a Discord-only
/// user). Never creates a user — that's <see cref="RegisterEmail.RegisterEmailCommand"/>.
/// </summary>
public record LinkEmailCommand(Guid UserId, string Email, string Password) : IRequest<LinkEmailResult>;

public enum LinkEmailOutcome
{
    Linked,
    UserNotFound,
    AlreadyHasEmail,
    InvalidEmail,
    WeakPassword,
    EmailAlreadyUsed
}

public record LinkEmailResult(LinkEmailOutcome Outcome, AuthResultDto? User, string? Token);
