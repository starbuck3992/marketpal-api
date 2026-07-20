using MarketPal.Domain.Auth;

namespace MarketPal.Application.Common.Interfaces;

public interface IUserRepository : IRepository<User>
{
    Task<User?> GetByDiscordIdAsync(string discordId, CancellationToken ct = default);
    Task<User?> GetByEmailAsync(string email, CancellationToken ct = default);

    /// <summary>
    /// Users whose next token grant is due (NextTokenGrantAt &lt;= now) and who currently
    /// hold an entitlement (Patreon or Stripe). Backed by the composite
    /// (EntitlementSource, NextTokenGrantAt) index.
    /// </summary>
    Task<List<User>> GetUsersDueForTokenGrantAsync(DateTime now, CancellationToken ct = default);

    /// <summary>
    /// Atomically debits <paramref name="amount"/> tokens from the user's balance if (and only if)
    /// they currently hold at least that many. Returns true on success, false if insufficient.
    /// Backed by a single conditional UPDATE so concurrent calls cannot double-spend.
    /// </summary>
    Task<bool> TryDebitTokensAsync(Guid userId, int amount, CancellationToken ct = default);

    /// <summary>
    /// Adds <paramref name="amount"/> tokens to the user's balance. Used to refund a previously
    /// successful debit when the work the user paid for failed (e.g., AI call threw).
    /// </summary>
    Task AddTokensAsync(Guid userId, int amount, CancellationToken ct = default);

    /// <summary>
    /// Lightweight auth lookup: the user's email + username for a given id, or null if no such user
    /// exists. AsNoTracking projection — runs on every authenticated request (JWT validation), so it
    /// must stay cheap. A null result means the token is orphaned (user deleted / DB reseeded).
    /// </summary>
    Task<UserAuthInfo?> GetAuthInfoAsync(Guid id, CancellationToken ct = default);

    /// <summary>The user's UI/content language (locale code), or null if no such user exists.</summary>
    Task<string?> GetLanguageAsync(Guid id, CancellationToken ct = default);

    /// <summary>
    /// Which delivery channels the user can actually receive on (has a linked email / a linked Discord id) —
    /// an AsNoTracking projection used to reject an alert whose chosen channel can't be delivered. Null if no
    /// such user exists.
    /// </summary>
    Task<UserChannelLinks?> GetChannelLinksAsync(Guid id, CancellationToken ct = default);

    /// <summary>
    /// Delivery targets (email, Discord id, language) for a set of user ids — an AsNoTracking projection
    /// for the alert-delivery drain, which must not hold entities in the change tracker (it clears the
    /// tracker mid-loop during AI-summary persistence).
    /// </summary>
    Task<List<DeliveryRecipient>> GetDeliveryRecipientsAsync(
        IReadOnlyCollection<Guid> ids, CancellationToken ct = default);

    /// <summary>Sets the user's UI/content language. Returns false if no such user exists.</summary>
    Task<bool> SetLanguageAsync(Guid id, string language, CancellationToken ct = default);
}

/// <summary>Minimal user identity for auth + observability. A null lookup result means no such user.</summary>
public record UserAuthInfo(string? Email, string Username);

/// <summary>A user's alert-delivery targets. Email / DiscordId are null when that channel isn't linked.</summary>
public record DeliveryRecipient(Guid Id, string? Email, string? DiscordId, string Language);

/// <summary>Which delivery channels a user has linked. Used to validate alert delivery-channel choices.</summary>
public record UserChannelLinks(bool HasEmail, bool HasDiscord);
