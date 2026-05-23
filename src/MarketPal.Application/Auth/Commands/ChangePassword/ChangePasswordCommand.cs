using MediatR;

namespace MarketPal.Application.Auth.Commands.ChangePassword;

public record ChangePasswordCommand(Guid UserId, string CurrentPassword, string NewPassword)
    : IRequest<ChangePasswordResult>;

public enum ChangePasswordOutcome
{
    Success,
    UserNotFound,
    NoPasswordSet,
    WrongCurrentPassword,
    WeakNewPassword
}

public record ChangePasswordResult(ChangePasswordOutcome Outcome);
