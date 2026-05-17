using MarketPal.Application.Auth.Dtos;
using MarketPal.Application.Common;
using MarketPal.Application.Common.Interfaces;
using MarketPal.Domain.Auth;
using MediatR;
using Microsoft.Extensions.Configuration;

namespace MarketPal.Application.Auth.Commands.DiscordLogin;

public class DiscordLoginHandler(
    IDiscordAuthService discordAuth,
    IUserRepository userRepository,
    ISubscriptionRepository subscriptionRepository,
    IJwtService jwtService,
    PatreonEntitlementSyncer patreonSyncer,
    IConfiguration configuration) : IRequestHandler<DiscordLoginCommand, DiscordLoginResult>
{
    public async Task<DiscordLoginResult> Handle(DiscordLoginCommand request, CancellationToken ct)
    {
        var tokenResponse = await discordAuth.ExchangeCodeAsync(request.Code, request.RedirectUri, ct);
        var discordUser = await discordAuth.GetCurrentUserAsync(tokenResponse.AccessToken, ct);

        // Login is open to anyone with a valid Discord account. The Patreon role only
        // determines the PatreonMember flag (gives the discount on Stripe tiers).
        var guildId = configuration["Discord:GuildId"]!;
        var requiredRoleId = configuration["Discord:RequiredRoleId"]!;
        var member = await discordAuth.GetGuildMemberAsync(tokenResponse.AccessToken, guildId, ct);
        var hasPatreonRole = member?.Roles.Contains(requiredRoleId) ?? false;

        var user = await userRepository.GetByDiscordIdAsync(discordUser.Id, ct);
        if (user is null)
        {
            user = new User
            {
                Id = Guid.NewGuid(),
                DiscordId = discordUser.Id,
                Username = discordUser.Username,
                GlobalName = discordUser.GlobalName,
                Avatar = discordUser.Avatar,
                PatreonMember = hasPatreonRole,
                LastLoginAt = DateTime.UtcNow,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };
            userRepository.AddRange([user]);
        }
        else
        {
            user.Username = discordUser.Username;
            user.GlobalName = discordUser.GlobalName;
            user.Avatar = discordUser.Avatar;
            user.LastLoginAt = DateTime.UtcNow;
            user.UpdatedAt = DateTime.UtcNow;

            // Reconciles PatreonMember flag and syncs the Stripe coupon if the user has
            // an active subscription. Idempotent — no-op when the flag hasn't changed.
            await patreonSyncer.SyncAsync(user, hasPatreonRole, ct);

            userRepository.UpdateRange([user]);
        }

        await userRepository.SaveChangesAsync(ct);

        var token = jwtService.GenerateToken(user.Id, user.DiscordId);

        var avatarUrl = discordUser.Avatar is not null
            ? $"https://cdn.discordapp.com/avatars/{discordUser.Id}/{discordUser.Avatar}.png"
            : null;

        var subscription = await subscriptionRepository.GetByUserIdAsync(user.Id, ct);
        var plan = EffectivePlanResolver.Resolve(user, subscription);

        var dto = new AuthResultDto(user.Id, user.DiscordId, user.Email, user.Username, user.GlobalName, avatarUrl, user.PatreonMember, plan);
        return new DiscordLoginResult(true, null, dto, token);
    }
}
