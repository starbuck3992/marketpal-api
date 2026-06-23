using MarketPal.Application.Common.Interfaces;

namespace MarketPal.Application.Common;

public class SymbolChangeResolver
{
    private const int MaxRenameHops = 5;

    private readonly IFmpClient _fmpClient;
    private Dictionary<string, string>? _map;

    public SymbolChangeResolver(IFmpClient fmpClient)
    {
        _fmpClient = fmpClient;
    }

    public async Task LoadAsync(CancellationToken ct = default)
    {
        if (_map is not null) return;

        var items = await _fmpClient.GetSymbolChangeListAsync(ct);

        _map = items
            .GroupBy(i => i.OldSymbol)
            .ToDictionary(
                g => g.Key,
                g => g.OrderByDescending(i => i.Date).First().NewSymbol);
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
