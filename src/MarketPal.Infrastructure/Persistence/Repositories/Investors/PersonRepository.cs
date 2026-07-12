using MarketPal.Application.Common.Interfaces;
using MarketPal.Domain.Investors;
using Microsoft.EntityFrameworkCore;

namespace MarketPal.Infrastructure.Persistence.Repositories.Investors;

public class PersonRepository : RepositoryBase<Person>, IPersonRepository
{
    private readonly AppDbContext _context;

    public PersonRepository(AppDbContext context) : base(context)
    {
        _context = context;
    }

    public async Task<Dictionary<string, Person>> GetTrackedBySlugsAsync(
        IReadOnlyCollection<string> slugs, CancellationToken ct = default)
    {
        if (slugs.Count == 0) return new Dictionary<string, Person>();

        var matches = await _context.Persons
            .Where(p => slugs.Contains(p.Slug))
            .ToListAsync(ct);

        return matches.ToDictionary(p => p.Slug);
    }

    public async Task<Person?> GetBySlugWithPrimaryFilerAsync(string slug, CancellationToken ct = default)
    {
        return await _context.Persons
            .AsNoTracking()
            .Include(p => p.PrimaryFiler!)
                .ThenInclude(f => f.Performance)
            .SingleOrDefaultAsync(p => p.Slug == slug, ct);
    }

    public async Task<List<Person>> GetByPrimaryFilerIdAsync(Guid filerId, CancellationToken ct = default)
    {
        return await _context.Persons
            .AsNoTracking()
            .Where(p => p.PrimaryFilerId == filerId)
            .OrderBy(p => p.Name)
            .ToListAsync(ct);
    }

    public async Task<ILookup<Guid, Person>> GetByPrimaryFilerIdsAsync(
        IReadOnlyCollection<Guid> filerIds, CancellationToken ct = default)
    {
        if (filerIds.Count == 0) return Enumerable.Empty<Person>().ToLookup(p => p.PrimaryFilerId);

        var rows = await _context.Persons
            .AsNoTracking()
            .Where(p => filerIds.Contains(p.PrimaryFilerId))
            .OrderBy(p => p.Name)
            .ToListAsync(ct);

        return rows.ToLookup(p => p.PrimaryFilerId);
    }

    public async Task<List<Person>> GetAllAsync(CancellationToken ct = default)
    {
        return await _context.Persons
            .OrderBy(p => p.Name)
            .ToListAsync(ct);
    }

    public void Remove(Person person) => _context.Persons.Remove(person);
}
