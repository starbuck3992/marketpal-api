using MarketPal.Application.Common.Interfaces;
using MarketPal.Domain.Market;
using Microsoft.EntityFrameworkCore;

namespace MarketPal.Infrastructure.Persistence.Repositories;

public class SymbolChangeRepository : RepositoryBase<SymbolChange>, ISymbolChangeRepository
{
    private readonly AppDbContext _context;

    public SymbolChangeRepository(AppDbContext context) : base(context)
    {
        _context = context;
    }

    public async Task<List<SymbolChange>> GetAllAsync(CancellationToken ct = default)
    {
        return await _context.SymbolChanges.AsNoTracking().ToListAsync(ct);
    }

    public async Task<HashSet<(string OldSymbol, string NewSymbol)>> GetExistingPairsAsync(CancellationToken ct = default)
    {
        var rows = await _context.SymbolChanges
            .AsNoTracking()
            .Select(s => new { s.OldSymbol, s.NewSymbol })
            .ToListAsync(ct);

        return rows.Select(r => (r.OldSymbol, r.NewSymbol)).ToHashSet();
    }
}
