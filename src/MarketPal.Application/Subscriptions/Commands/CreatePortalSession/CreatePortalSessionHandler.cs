using MarketPal.Application.Common.Interfaces;
using MediatR;

namespace MarketPal.Application.Subscriptions.Commands.CreatePortalSession;

public class CreatePortalSessionHandler(
    IUserRepository userRepository,
    ISubscriptionRepository subscriptionRepository,
    IStripeService stripeService)
    : IRequestHandler<CreatePortalSessionCommand, CreatePortalSessionResult>
{
    public async Task<CreatePortalSessionResult> Handle(CreatePortalSessionCommand cmd, CancellationToken ct)
    {
        var user = await userRepository.GetByIdAsync(cmd.UserId, ct);
        if (user is null)
            return new CreatePortalSessionResult(CreatePortalSessionOutcome.UserNotFound, null);

        var sub = await subscriptionRepository.GetByUserIdAsync(user.Id, ct);
        if (sub is null)
            return new CreatePortalSessionResult(CreatePortalSessionOutcome.NoSubscription, null);

        var url = await stripeService.CreatePortalSessionAsync(
            sub.StripeCustomerId, cmd.ReturnUrl, usePatreonConfig: user.PatreonMember, ct);
        return new CreatePortalSessionResult(CreatePortalSessionOutcome.Created, url);
    }
}
