using MarketPal.Application.Auth.Dtos;
using MarketPal.Application.Common;
using MarketPal.Application.Common.Interfaces;
using MediatR;

namespace MarketPal.Application.Auth.Commands.EmailLogin;

public class EmailLoginHandler(
    IUserRepository userRepository,
    ISubscriptionRepository subscriptionRepository,
    IPasswordHasher passwordHasher,
    IJwtService jwtService) : IRequestHandler<EmailLoginCommand, EmailLoginResult>
{
    public async Task<EmailLoginResult> Handle(EmailLoginCommand request, CancellationToken ct)
    {
        var email = request.Email?.Trim().ToLowerInvariant() ?? string.Empty;
        var password = request.Password ?? string.Empty;

        var user = await userRepository.GetByEmailAsync(email, ct);

        // Single failure code regardless of which check fails — avoids account-enumeration
        // (response shouldn't differ between "no such email" and "wrong password").
        if (user?.PasswordHash is null || !passwordHasher.Verify(user.PasswordHash, password))
            return new EmailLoginResult(EmailLoginOutcome.InvalidCredentials, null, null);

        user.LastLoginAt = DateTime.UtcNow;
        user.UpdatedAt = DateTime.UtcNow;
        userRepository.UpdateRange([user]);
        await userRepository.SaveChangesAsync(ct);

        var subscription = await subscriptionRepository.GetByUserIdAsync(user.Id, ct);
        var plan = EffectivePlanResolver.Resolve(user, subscription);

        var token = jwtService.GenerateToken(user.Id, user.DiscordId);
        var dto = new AuthResultDto(user.Id, user.DiscordId, user.Email, user.Username, user.GlobalName, null, user.PatreonMember, plan);
        return new EmailLoginResult(EmailLoginOutcome.Success, dto, token);
    }
}
