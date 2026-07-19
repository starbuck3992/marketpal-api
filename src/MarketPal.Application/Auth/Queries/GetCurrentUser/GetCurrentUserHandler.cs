using MarketPal.Application.Alerts;
using MarketPal.Application.Auth.Dtos;
using MarketPal.Application.Common;
using MarketPal.Application.Common.Interfaces;
using MediatR;

namespace MarketPal.Application.Auth.Queries.GetCurrentUser;

public class GetCurrentUserHandler(
    IUserRepository userRepository,
    ISubscriptionRepository subscriptionRepository,
    IAlertLimitService alertLimitService)
    : IRequestHandler<GetCurrentUserQuery, CurrentUserDto?>
{
    public async Task<CurrentUserDto?> Handle(GetCurrentUserQuery request, CancellationToken ct)
    {
        var user = await userRepository.GetByIdAsync(request.UserId, ct);
        if (user is null) return null;

        var avatarUrl = AvatarUrls.Discord(user.DiscordId, user.Avatar);

        var subscription = await subscriptionRepository.GetByUserIdAsync(user.Id, ct);
        var plan = EffectivePlanResolver.Resolve(user, subscription);
        var alertLimit = alertLimitService.LimitFor(plan);

        return new CurrentUserDto(user.Id, user.DiscordId, user.Email, user.Username, user.GlobalName, avatarUrl, user.PatreonMember, plan, user.Language, alertLimit);
    }
}
