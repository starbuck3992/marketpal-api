using MarketPal.Domain.Billing;
using MediatR;

namespace MarketPal.Application.Subscriptions.Commands.CreateCheckoutSession;

public record CreateCheckoutSessionCommand(
    Guid UserId,
    SubscriptionPlan Plan,
    string SuccessUrl,
    string CancelUrl) : IRequest<CreateCheckoutSessionResult>;

public enum CreateCheckoutSessionOutcome
{
    Created,
    UserNotFound,
    AlreadySubscribed,
    PlanAlreadyEntitled
}

public record CreateCheckoutSessionResult(
    CreateCheckoutSessionOutcome Outcome,
    string? Url);
