using MarketPal.Application.Common.Interfaces;
using MarketPal.Domain.Auth;
using Microsoft.EntityFrameworkCore;

namespace MarketPal.Infrastructure.Persistence.Repositories;

public class UserRepository : RepositoryBase<User>, IUserRepository
{
    private readonly AppDbContext _context;

    public UserRepository(AppDbContext context) : base(context)
    {
        _context = context;
    }

    public async Task<User?> GetByDiscordIdAsync(string discordId, CancellationToken ct = default)
    {
        // Deleted accounts carry scrambled deleted_* identifiers; exclude them so a live login can
        // never resolve to a tombstone.
        return await _context.Users.SingleOrDefaultAsync(
            u => u.DiscordId == discordId && u.DeletedAt == null, ct);
    }

    public async Task<User?> GetByEmailAsync(string email, CancellationToken ct = default)
    {
        // Emails are stored lowercased on write; match here too so callers don't have to.
        var normalized = email.Trim().ToLowerInvariant();
        return await _context.Users.SingleOrDefaultAsync(
            u => u.Email == normalized && u.DeletedAt == null, ct);
    }

    public async Task<List<User>> GetUsersDueForTokenGrantAsync(DateTime now, CancellationToken ct = default)
    {
        return await _context.Users
            .Where(u => u.EntitlementSource != EntitlementSource.None
                        && u.NextTokenGrantAt != null
                        && u.NextTokenGrantAt <= now)
            .ToListAsync(ct);
    }

    public async Task<bool> TryDebitTokensAsync(Guid userId, int amount, CancellationToken ct = default)
    {
        // Single conditional UPDATE — the WHERE clause guards the balance, so concurrent
        // callers cannot double-spend. 0 rows affected => insufficient balance.
        var rowsAffected = await _context.Users
            .Where(u => u.Id == userId && u.TokenBalance >= amount)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(u => u.TokenBalance, u => u.TokenBalance - amount)
                .SetProperty(u => u.UpdatedAt, _ => DateTime.UtcNow), ct);

        return rowsAffected > 0;
    }

    public async Task AddTokensAsync(Guid userId, int amount, CancellationToken ct = default)
    {
        await _context.Users
            .Where(u => u.Id == userId)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(u => u.TokenBalance, u => u.TokenBalance + amount)
                .SetProperty(u => u.UpdatedAt, _ => DateTime.UtcNow), ct);
    }

    public async Task<UserAuthInfo?> GetAuthInfoAsync(Guid id, CancellationToken ct = default)
    {
        // A deleted (anonymized) user reads as "no such user" here, so JwtUserEnrichment fails the
        // token — any JWT issued before deletion stops working immediately.
        return await _context.Users
            .AsNoTracking()
            .Where(u => u.Id == id && u.DeletedAt == null)
            .Select(u => new UserAuthInfo(u.Email, u.Username))
            .FirstOrDefaultAsync(ct);
    }

    public async Task<string?> GetLanguageAsync(Guid id, CancellationToken ct = default)
    {
        return await _context.Users
            .AsNoTracking()
            .Where(u => u.Id == id)
            .Select(u => u.Language)
            .FirstOrDefaultAsync(ct);
    }

    public async Task<UserChannelLinks?> GetChannelLinksAsync(Guid id, CancellationToken ct = default)
    {
        // Deleted (anonymized) users carry scrambled deleted_* identifiers — treat them as "no such user"
        // so alert creation can't validate against a tombstone.
        return await _context.Users
            .AsNoTracking()
            .Where(u => u.Id == id && u.DeletedAt == null)
            .Select(u => new UserChannelLinks(u.Email != null, u.DiscordId != null))
            .FirstOrDefaultAsync(ct);
    }

    public async Task<List<DeliveryRecipient>> GetDeliveryRecipientsAsync(
        IReadOnlyCollection<Guid> ids, CancellationToken ct = default)
    {
        // Exclude deleted (anonymized) users so a queued fire never dispatches to a scrambled
        // deleted_* email/Discord id — the caller treats a missing recipient as "user not found".
        return await _context.Users
            .AsNoTracking()
            .Where(u => ids.Contains(u.Id) && u.DeletedAt == null)
            .Select(u => new DeliveryRecipient(u.Id, u.Email, u.DiscordId, u.Language))
            .ToListAsync(ct);
    }

    public async Task<bool> SetLanguageAsync(Guid id, string language, CancellationToken ct = default)
    {
        var rowsAffected = await _context.Users
            .Where(u => u.Id == id)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(u => u.Language, language)
                .SetProperty(u => u.UpdatedAt, _ => DateTime.UtcNow), ct);

        return rowsAffected > 0;
    }
}
