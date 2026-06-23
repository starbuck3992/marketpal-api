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
}
