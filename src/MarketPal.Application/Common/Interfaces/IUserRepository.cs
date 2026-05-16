using MarketPal.Domain.Auth;

namespace MarketPal.Application.Common.Interfaces;

public interface IUserRepository : IRepository<User>
{
    Task<User?> GetByDiscordIdAsync(string discordId, CancellationToken ct = default);
    Task<User?> GetByEmailAsync(string email, CancellationToken ct = default);
}
