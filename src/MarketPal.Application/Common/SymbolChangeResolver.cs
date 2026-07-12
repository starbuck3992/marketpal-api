using MarketPal.Application.Common.Interfaces;

namespace MarketPal.Application.Common;

public class SymbolChangeResolver
{
    private const int MaxRenameHops = 5;

    private readonly ISymbolChangeRepository _repo;
    private Dictionary<string, string>? _map;

    public SymbolChangeResolver(ISymbolChangeRepository repo)
    {
        _repo = repo;
    }

    public async Task LoadAsync(CancellationToken ct = default)
    {
        if (_map is not null) return;

        // Reads from market.symbol_changes (kept fresh by ImportSymbolChanges); empty
        // until that import runs → identity resolution, and CUSIP still links renames.
        var items = await _repo.GetAllAsync(ct);

        _map = items
            .GroupBy(i => i.OldSymbol)
            .ToDictionary(
                g => g.Key,
                g => g.OrderByDescending(i => i.Date ?? DateOnly.MinValue).First().NewSymbol);
    }

    public string ResolveCurrent(string symbol)
    {
        if (_map is null)
            throw new InvalidOperationException($"{nameof(SymbolChangeResolver)}.{nameof(LoadAsync)} must be awaited before calling {nameof(ResolveCurrent)}.");

        var current = symbol.Trim().ToUpperInvariant();

        for (var hops = 0; hops < MaxRenameHops; hops++)
        {
            if (!_map.TryGetValue(current, out var next)) break;
            if (next == current) break;
            current = next;
        }

        return current;
    }
}
