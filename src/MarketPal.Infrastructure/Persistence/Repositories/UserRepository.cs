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
        return await _context.Users.SingleOrDefaultAsync(u => u.DiscordId == discordId, ct);
    }
}
