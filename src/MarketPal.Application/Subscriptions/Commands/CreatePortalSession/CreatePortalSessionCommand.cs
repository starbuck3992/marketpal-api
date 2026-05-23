using MediatR;

namespace MarketPal.Application.Subscriptions.Commands.CreatePortalSession;

public record CreatePortalSessionCommand(
    Guid UserId,
    string ReturnUrl) : IRequest<CreatePortalSessionResult>;

public enum CreatePortalSessionOutcome
{
    Created,
    UserNotFound,
    NoSubscription
}

public record CreatePortalSessionResult(
    CreatePortalSessionOutcome Outcome,
    string? Url);
