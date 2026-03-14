using MarketPal.Application.Auth.Dtos;
using MarketPal.Application.Common.Interfaces;
using MarketPal.Domain.Auth;
using MediatR;
using Microsoft.Extensions.Configuration;

namespace MarketPal.Application.Auth.Commands.DiscordLogin;

public class DiscordLoginHandler(
    IDiscordAuthService discordAuth,
    IUserRepository userRepository,
    IJwtService jwtService,
    IConfiguration configuration) : IRequestHandler<DiscordLoginCommand, DiscordLoginResult>
{
    public async Task<DiscordLoginResult> Handle(DiscordLoginCommand request, CancellationToken ct)
    {
        // Exchange code for access token
        var tokenResponse = await discordAuth.ExchangeCodeAsync(request.Code, request.RedirectUri, ct);

        // Get Discord user info
        var discordUser = await discordAuth.GetCurrentUserAsync(tokenResponse.AccessToken, ct);

        // Check guild membership and role // TODO get from David
        var guildId = configuration["Discord:GuildId"]!;
        var requiredRoleId = configuration["Discord:RequiredRoleId"]!;

        var member = await discordAuth.GetGuildMemberAsync(tokenResponse.AccessToken, guildId, ct);
        if (member is null)
            return new DiscordLoginResult(false, "You are not a member of the required Discord server.", null, null);

        if (!member.Roles.Contains(requiredRoleId))
            return new DiscordLoginResult(false, "You do not have the required role. Please check your Patreon subscription.", null, null);

        // Upsert user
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
                Tier = "member", // TODO create constants for tiers or records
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
            user.Tier = "member";
            user.LastLoginAt = DateTime.UtcNow;
            user.UpdatedAt = DateTime.UtcNow;
            userRepository.UpdateRange([user]);
        }

        await userRepository.SaveChangesAsync(ct);

        // Generate JWT
        var token = jwtService.GenerateToken(user.Id, user.DiscordId, user.Tier);

        var avatarUrl = discordUser.Avatar is not null
            ? $"https://cdn.discordapp.com/avatars/{discordUser.Id}/{discordUser.Avatar}.png"
            : null;

        var dto = new AuthResultDto(user.Id, user.DiscordId, user.Username, user.GlobalName, avatarUrl, user.Tier);
        return new DiscordLoginResult(true, null, dto, token);
    }
}
