using MarketPal.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace MarketPal.Infrastructure.Persistence.Repositories;

// Base of all repositories, providing common methods for CRUD operations. Specific repositories can extend this base class to implement additional methods as needed.
public abstract class RepositoryBase<TEntity> where TEntity : BaseEntity
{
    private readonly AppDbContext _context;
    
    protected RepositoryBase(AppDbContext context)
    {
        _context = context;
    }
    
    public async Task<List<TEntity>> GetByIdsAsync(List<Guid> ids, CancellationToken ct = default)
    {
        return await _context.Set<TEntity>().Where(e => ids.Contains(e.Id)).ToListAsync(ct);
    }

    public void AddRange(List<TEntity> entities)
    {
        _context.Set<TEntity>().AddRange(entities);
    }

    public void UpdateRange(List<TEntity> entities)
    {
        _context.Set<TEntity>().UpdateRange(entities);
    }

    public Task SaveChangesAsync(CancellationToken ct = default)
    {
        return _context.SaveChangesAsync(ct);
    }
}