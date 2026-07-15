using MarketPal.Application.Auth.Dtos;
using MarketPal.Application.Common;
using MarketPal.Application.Common.Interfaces;
using MediatR;
using Microsoft.Extensions.Configuration;

namespace MarketPal.Application.Auth.Commands.LinkDiscord;

public class LinkDiscordHandler(
    IDiscordAuthService discordAuth,
    IUserRepository userRepository,
    ISubscriptionRepository subscriptionRepository,
    IJwtService jwtService,
    PatreonEntitlementSyncer patreonSyncer,
    IConfiguration configuration) : IRequestHandler<LinkDiscordCommand, LinkDiscordResult>
{
    public async Task<LinkDiscordResult> Handle(LinkDiscordCommand request, CancellationToken ct)
    {
        var user = await userRepository.GetByIdAsync(request.UserId, ct);
        if (user is null)
            return Fail(LinkDiscordOutcome.UserNotFound);

        // One Discord per account — we don't swap or merge.
        if (user.DiscordId is not null)
            return Fail(LinkDiscordOutcome.AlreadyHasDiscord);

        var tokenResponse = await discordAuth.ExchangeCodeAsync(request.Code, request.RedirectUri, ct);
        var discordUser = await discordAuth.GetCurrentUserAsync(tokenResponse.AccessToken, ct);

        // That Discord identity is already attached elsewhere → reject (the other account must be
        // deleted first). The DB's filtered-unique index would reject it too; this returns a clean 409.
        var existing = await userRepository.GetByDiscordIdAsync(discordUser.Id, ct);
        if (existing is not null)
            return Fail(LinkDiscordOutcome.DiscordAlreadyUsed);

        // Same Patreon signal as a fresh Discord login: guild role → PatreonMember flag.
        var guildId = configuration["Discord:GuildId"]!;
        var requiredRoleId = configuration["Discord:RequiredRoleId"]!;
        var member = await discordAuth.GetGuildMemberAsync(tokenResponse.AccessToken, guildId, ct);
        var hasPatreonRole = member?.Roles.Contains(requiredRoleId) ?? false;

        // Attach the Discord identity but keep the username the user already chose; only pull the
        // Discord global name + avatar for display.
        user.DiscordId = discordUser.Id;
        user.GlobalName = discordUser.GlobalName;
        user.Avatar = discordUser.Avatar;
        user.UpdatedAt = DateTime.UtcNow;

        // Reconciles PatreonMember + entitlement/tokens (and Stripe coupon when a sub is active).
        // Idempotent — a no-op when the flag doesn't change.
        await patreonSyncer.SyncAsync(user, hasPatreonRole, ct);

        userRepository.UpdateRange([user]);
        await userRepository.SaveChangesAsync(ct);

        var subscription = await subscriptionRepository.GetByUserIdAsync(user.Id, ct);
        var plan = EffectivePlanResolver.Resolve(user, subscription);

        var token = jwtService.GenerateToken(user.Id, user.DiscordId);
        var dto = new AuthResultDto(
            user.Id, user.DiscordId, user.Email, user.Username, user.GlobalName,
            AvatarUrls.Discord(user.DiscordId, user.Avatar), user.PatreonMember, plan);
        return new LinkDiscordResult(LinkDiscordOutcome.Linked, dto, token);
    }

    private static LinkDiscordResult Fail(LinkDiscordOutcome outcome) => new(outcome, null, null);
}
