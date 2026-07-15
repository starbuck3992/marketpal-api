using MarketPal.Application.Auth.Dtos;
using MarketPal.Application.Common;
using MarketPal.Application.Common.Interfaces;
using MediatR;

namespace MarketPal.Application.Auth.Commands.LinkEmail;

public class LinkEmailHandler(
    IUserRepository userRepository,
    ISubscriptionRepository subscriptionRepository,
    IPasswordHasher passwordHasher,
    IJwtService jwtService) : IRequestHandler<LinkEmailCommand, LinkEmailResult>
{
    public async Task<LinkEmailResult> Handle(LinkEmailCommand request, CancellationToken ct)
    {
        var user = await userRepository.GetByIdAsync(request.UserId, ct);
        if (user is null)
            return Fail(LinkEmailOutcome.UserNotFound);

        // One credential of each kind per account — we don't merge or swap emails here.
        if (user.Email is not null)
            return Fail(LinkEmailOutcome.AlreadyHasEmail);

        var email = request.Email.Trim().ToLowerInvariant();
        if (!EmailValidator.IsValid(email))
            return Fail(LinkEmailOutcome.InvalidEmail);

        if (!PasswordPolicy.IsStrong(request.Password))
            return Fail(LinkEmailOutcome.WeakPassword);

        // Taken by another account → reject. No merging (the other account must be deleted first).
        var existing = await userRepository.GetByEmailAsync(email, ct);
        if (existing is not null)
            return Fail(LinkEmailOutcome.EmailAlreadyUsed);

        user.Email = email;
        user.PasswordHash = passwordHasher.Hash(request.Password);
        user.UpdatedAt = DateTime.UtcNow;
        userRepository.UpdateRange([user]);
        await userRepository.SaveChangesAsync(ct);

        var subscription = await subscriptionRepository.GetByUserIdAsync(user.Id, ct);
        var plan = EffectivePlanResolver.Resolve(user, subscription);

        var token = jwtService.GenerateToken(user.Id, user.DiscordId);
        var dto = new AuthResultDto(
            user.Id, user.DiscordId, user.Email, user.Username, user.GlobalName,
            AvatarUrls.Discord(user.DiscordId, user.Avatar), user.PatreonMember, plan);
        return new LinkEmailResult(LinkEmailOutcome.Linked, dto, token);
    }

    private static LinkEmailResult Fail(LinkEmailOutcome outcome) => new(outcome, null, null);
}
