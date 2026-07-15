using MarketPal.Application.Common;
using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Common.Settings;
using MarketPal.Domain.Billing;
using Microsoft.Extensions.Options;

namespace MarketPal.Application.Alerts;

public class AlertLimitService(
    IOptions<AlertOptions> options,
    IUserRepository userRepository,
    ISubscriptionRepository subscriptionRepository,
    IAlertRepository alertRepository) : IAlertLimitService
{
    private readonly AlertOptions _options = options.Value;

    public int TotalAlertCap => _options.TotalAlertCap;

    public int LimitFor(SubscriptionPlan? plan) => plan switch
    {
        null => _options.EnabledLimits.NoSubscription,
        SubscriptionPlan.Tier1 => _options.EnabledLimits.Tier1,
        SubscriptionPlan.Tier2 => _options.EnabledLimits.Tier2,
        SubscriptionPlan.Tier3 => _options.EnabledLimits.Tier3,
        _ => 0
    };

    public async Task<bool> CanEnableMoreAsync(Guid userId, CancellationToken ct = default)
    {
        var user = await userRepository.GetByIdAsync(userId, ct);
        if (user is null) return false;

        var subscription = await subscriptionRepository.GetByUserIdAsync(userId, ct);
        var limit = LimitFor(EffectivePlanResolver.Resolve(user, subscription));
        if (limit <= 0) return false;

        var enabled = await alertRepository.CountEnabledByUserIdAsync(userId, ct);
        return enabled < limit;
    }

    public async Task ReconcileEnabledAsync(Guid userId, SubscriptionPlan? plan, CancellationToken ct = default)
    {
        await alertRepository.DisableEnabledExceptNewestAsync(userId, LimitFor(plan), ct);
    }
}
