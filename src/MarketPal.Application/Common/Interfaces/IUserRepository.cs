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
}
