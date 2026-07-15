using System.Security.Cryptography;
using MarketPal.Application.Common;
using MarketPal.Application.Common.Interfaces;
using MarketPal.Domain.Billing;
using MediatR;

namespace MarketPal.Application.Auth.Commands.DeleteAccount;

public class DeleteAccountHandler(
    IUserRepository userRepository,
    ISubscriptionRepository subscriptionRepository,
    IAlertRepository alertRepository) : IRequestHandler<DeleteAccountCommand, DeleteAccountResult>
{
    public async Task<DeleteAccountResult> Handle(DeleteAccountCommand request, CancellationToken ct)
    {
        var user = await userRepository.GetByIdAsync(request.UserId, ct);
        if (user is null)
            return new DeleteAccountResult(DeleteAccountOutcome.UserNotFound);

        // A live subscription keeps billing Stripe after the account is gone. We don't cancel it
        // here — the user must cancel first via the customer portal, then delete.
        var subscription = await subscriptionRepository.GetByUserIdAsync(user.Id, ct);
        if (subscription is { Status: SubscriptionStatus.Active
                                      or SubscriptionStatus.Canceling
                                      or SubscriptionStatus.PastDue })
            return new DeleteAccountResult(DeleteAccountOutcome.ActiveSubscription);

        var now = DateTime.UtcNow;
        var anonId = NewAnonymizedId();

        // Scramble every identifier. Email + DiscordId sit behind filtered-unique indexes; a fresh
        // random per deletion keeps them collision-free without freeing the real values for reuse.
        user.Email = anonId;
        user.DiscordId = anonId;
        user.Username = anonId;
        user.GlobalName = null;
        user.Avatar = null;
        user.PasswordHash = null;
        user.PatreonMember = false;
        user.DeletedAt = now;

        // Tokens to zero, no future grant. Sets UpdatedAt.
        EntitlementGrants.RevokeAll(user);

        userRepository.UpdateRange([user]);
        await userRepository.SaveChangesAsync(ct);

        // Silence the account's alerts so the evaluation engine stops generating fires for it. Alert
        // delivery is the only channel that pushes to a user's (now-scrambled) contact info; the
        // delivery drain also excludes deleted users, which drops any already-queued fire.
        await alertRepository.DisableAllForUserAsync(user.Id, ct);

        return new DeleteAccountResult(DeleteAccountOutcome.Deleted);
    }

    private static string NewAnonymizedId() =>
        "deleted_" + Convert.ToHexString(RandomNumberGenerator.GetBytes(12)).ToLowerInvariant();
}
