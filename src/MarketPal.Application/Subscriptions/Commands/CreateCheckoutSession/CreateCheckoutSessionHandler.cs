using MarketPal.Application.Common.Interfaces;
using MarketPal.Domain.Billing;
using MediatR;

namespace MarketPal.Application.Subscriptions.Commands.CreateCheckoutSession;

public class CreateCheckoutSessionHandler(
    IUserRepository userRepository,
    ISubscriptionRepository subscriptionRepository,
    IStripeService stripeService)
    : IRequestHandler<CreateCheckoutSessionCommand, CreateCheckoutSessionResult>
{
    public async Task<CreateCheckoutSessionResult> Handle(CreateCheckoutSessionCommand cmd, CancellationToken ct)
    {
        var user = await userRepository.GetByIdAsync(cmd.UserId, ct);
        if (user is null)
            return new CreateCheckoutSessionResult(CreateCheckoutSessionOutcome.UserNotFound, null);

        // Patreon members already get Tier1 for free via the Discord role — selling them
        // a paid Tier1 would be a 0 CZK invoice after the discount and adds no value.
        if (user.PatreonMember && cmd.Plan == SubscriptionPlan.Tier1)
            return new CreateCheckoutSessionResult(CreateCheckoutSessionOutcome.PlanAlreadyEntitled, null);

        var existing = await subscriptionRepository.GetByUserIdAsync(user.Id, ct);
        if (existing is { Status: SubscriptionStatus.Active or SubscriptionStatus.Canceling or SubscriptionStatus.PastDue })
            return new CreateCheckoutSessionResult(CreateCheckoutSessionOutcome.AlreadySubscribed, null);

        var url = await stripeService.CreateCheckoutSessionAsync(
            customerEmail: null,
            plan: cmd.Plan,
            applyPatreonCoupon: user.PatreonMember,
            userId: user.Id,
            successUrl: cmd.SuccessUrl,
            cancelUrl: cmd.CancelUrl,
            ct: ct);

        return new CreateCheckoutSessionResult(CreateCheckoutSessionOutcome.Created, url);
    }
}
