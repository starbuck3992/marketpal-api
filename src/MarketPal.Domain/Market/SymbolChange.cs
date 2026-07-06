using MarketPal.Domain.Common;

namespace MarketPal.Domain.Market;

/// <summary>
/// A ticker rename (e.g. ZI → GTM), sourced from FMP's symbol-change feed and
/// persisted so the resolver reads it from our DB instead of re-fetching ~5k
/// entries on every sync. Append-only history — renames don't un-happen.
/// </summary>
public class SymbolChange : BaseEntity
{
    public DateOnly? Date { get; set; }
    public required string OldSymbol { get; set; }
    public required string NewSymbol { get; set; }
    public string? Name { get; set; }
}
