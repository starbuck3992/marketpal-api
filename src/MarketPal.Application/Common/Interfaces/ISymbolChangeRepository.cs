using MarketPal.Domain.Market;

namespace MarketPal.Application.Common.Interfaces;

public interface ISymbolChangeRepository : IRepository<SymbolChange>
{
    /// <summary>All rename rows — the resolver builds its old→new map from these.</summary>
    Task<List<SymbolChange>> GetAllAsync(CancellationToken ct = default);

    /// <summary>Existing (OldSymbol, NewSymbol) pairs — for append-only import dedup.</summary>
    Task<HashSet<(string OldSymbol, string NewSymbol)>> GetExistingPairsAsync(CancellationToken ct = default);
}
