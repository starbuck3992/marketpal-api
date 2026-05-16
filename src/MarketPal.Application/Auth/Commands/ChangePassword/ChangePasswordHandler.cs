using MarketPal.Application.Common;
using MarketPal.Application.Common.Interfaces;
using MediatR;

namespace MarketPal.Application.Auth.Commands.ChangePassword;

public class ChangePasswordHandler(
    IUserRepository userRepository,
    IPasswordHasher passwordHasher) : IRequestHandler<ChangePasswordCommand, ChangePasswordResult>
{
    public async Task<ChangePasswordResult> Handle(ChangePasswordCommand request, CancellationToken ct)
    {
        var user = await userRepository.GetByIdAsync(request.UserId, ct);
        if (user is null)
            return new ChangePasswordResult(ChangePasswordOutcome.UserNotFound);

        // Discord-only users have no password to change — they must keep using Discord login.
        if (user.PasswordHash is null)
            return new ChangePasswordResult(ChangePasswordOutcome.NoPasswordSet);

        if (!passwordHasher.Verify(user.PasswordHash, request.CurrentPassword))
            return new ChangePasswordResult(ChangePasswordOutcome.WrongCurrentPassword);

        if (!PasswordPolicy.IsStrong(request.NewPassword))
            return new ChangePasswordResult(ChangePasswordOutcome.WeakNewPassword);

        user.PasswordHash = passwordHasher.Hash(request.NewPassword);
        user.UpdatedAt = DateTime.UtcNow;
        userRepository.UpdateRange([user]);
        await userRepository.SaveChangesAsync(ct);

        return new ChangePasswordResult(ChangePasswordOutcome.Success);
    }
}
