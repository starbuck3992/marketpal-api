using MarketPal.Application.Alerts;
using MarketPal.Application.Common;
using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Common.Settings;
using MediatR;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace MarketPal.Application.Tokens.Commands.RenewTokenBalances;

public class RenewTokenBalancesHandler(
    IUserRepository userRepository,
    ISubscriptionRepository subscriptionRepository,
    IAlertLimitService alertLimitService,
    IOptions<StripeOptions> stripeOptions,
    ILogger<RenewTokenBalancesHandler> logger) : IRequestHandler<RenewTokenBalancesCommand>
{
    private readonly StripeOptions _stripeOptions = stripeOptions.Value;

    public async Task Handle(RenewTokenBalancesCommand request, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var dueUsers = await userRepository.GetUsersDueForTokenGrantAsync(now, ct);

        if (dueUsers.Count == 0)
        {
            logger.LogInformation("No users due for token grant");
            return;
        }

        var subs = await subscriptionRepository.GetByUserIdsAsync(dueUsers.Select(u => u.Id).ToList(), ct);

        var granted = 0;
        var revoked = 0;

        foreach (var user in dueUsers)
        {
            subs.TryGetValue(user.Id, out var sub);
            var plan = EffectivePlanResolver.Resolve(user, sub);

            if (plan is null)
            {
                // Lost entitlement entirely — zero out tokens, drop from the renewal loop.
                EntitlementGrants.RevokeAll(user);
                revoked++;
            }
            else
            {
                // Refresh tokens, advance NextTokenGrantAt by one month. EntitlementSource
                // is preserved by EffectivePlanResolver's outcome (Stripe sub => Stripe,
                // Patreon-only => Patreon — and Grant{Stripe,Patreon} sets it accordingly).
                if (user.EntitlementSource == Domain.Auth.EntitlementSource.Stripe && sub is not null)
                    EntitlementGrants.GrantStripe(user, plan.Value, _stripeOptions, now.AddMonths(1));
                else
                    EntitlementGrants.GrantPatreon(user, _stripeOptions);

                granted++;
            }

            // Monthly safety net: reconcile the enabled-alert limit to the user's current plan, catching
            // any drift a missed webhook/Patreon-sync left behind. Idempotent (no-op when within limit).
            await alertLimitService.ReconcileEnabledAsync(user.Id, plan, ct);
        }

        userRepository.UpdateRange(dueUsers);
        await userRepository.SaveChangesAsync(ct);

        logger.LogInformation(
            "Token renewal complete — granted: {Granted}, revoked: {Revoked}, total: {Total}",
            granted, revoked, dueUsers.Count);
    }
}
