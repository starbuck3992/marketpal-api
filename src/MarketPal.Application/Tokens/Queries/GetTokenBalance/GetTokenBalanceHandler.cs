using MarketPal.Application.Common;
using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Common.Settings;
using MarketPal.Application.Tokens.Dtos;
using MediatR;
using Microsoft.Extensions.Options;

namespace MarketPal.Application.Tokens.Queries.GetTokenBalance;

public class GetTokenBalanceHandler(
    IUserRepository userRepository,
    ISubscriptionRepository subscriptionRepository,
    IOptions<StripeOptions> stripeOptions)
    : IRequestHandler<GetTokenBalanceQuery, TokenBalanceDto?>
{
    private readonly StripeOptions _stripeOptions = stripeOptions.Value;

    public async Task<TokenBalanceDto?> Handle(GetTokenBalanceQuery request, CancellationToken ct)
    {
        var user = await userRepository.GetByIdAsync(request.UserId, ct);
        if (user is null) return null;

        var subscription = await subscriptionRepository.GetByUserIdAsync(user.Id, ct);
        var plan = EffectivePlanResolver.Resolve(user, subscription);

        // No effective plan => not entitled => 0 monthly allocation.
        var monthlyAllocation = plan.HasValue && _stripeOptions.Tiers.TryGetValue(plan.Value, out var tier)
            ? tier.Tokens
            : 0;

        return new TokenBalanceDto(
            Balance: user.TokenBalance,
            MonthlyAllocation: monthlyAllocation,
            ResetsAt: user.NextTokenGrantAt);
    }
}
