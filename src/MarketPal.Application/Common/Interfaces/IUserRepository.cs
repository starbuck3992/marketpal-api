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
}
