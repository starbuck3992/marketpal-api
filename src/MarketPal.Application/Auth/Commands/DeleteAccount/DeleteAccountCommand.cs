using MediatR;

namespace MarketPal.Application.Auth.Commands.DeleteAccount;

/// <summary>
/// Deletes the caller's account by anonymization: identifiers are scrambled to random
/// <c>deleted_*</c> values, the password is cleared, and entitlement is revoked. Rows the user
/// authored (portfolio, alerts, subscriptions, …) are kept — only the identity is erased.
/// </summary>
public record DeleteAccountCommand(Guid UserId) : IRequest<DeleteAccountResult>;

public enum DeleteAccountOutcome
{
    Deleted,
    UserNotFound,
    ActiveSubscription
}

public record DeleteAccountResult(DeleteAccountOutcome Outcome);
