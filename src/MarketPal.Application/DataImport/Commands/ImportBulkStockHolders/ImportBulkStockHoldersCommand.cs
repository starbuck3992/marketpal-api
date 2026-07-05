using MediatR;

namespace MarketPal.Application.DataImport.Commands.ImportBulkStockHolders;

/// <summary>
/// Pre-warms the all-holders cache (investors.stock_holders) for every distinct
/// symbol the curated filers hold in the latest quarter — the stocks users actually
/// reach from the investors module — so page views never pay the lazy FMP fetch.
/// Already-cached (symbol, quarter) pairs are skipped, making re-runs cheap and the
/// command safe to schedule after each 13F season (job: import-stock-holders-bulk).
/// <paramref name="MaxSymbols"/> caps the run for rate-limited keys (null = all).
/// </summary>
public record ImportBulkStockHoldersCommand(
    int? MaxSymbols = null,
    int MaxPagesPerSymbol = 30) : IRequest<ImportBulkStockHoldersResult>;

public record ImportBulkStockHoldersResult(
    int SymbolsTotal,
    int SymbolsImported,
    int SymbolsSkipped,
    int SymbolsEmpty,
    int SymbolsCapped,
    int HoldersImported,
    // Cached symbols whose missing/marker summary was re-fetched (1 FMP call each)
    // — heals summaries that failed during an FMP outage.
    int SummariesRefreshed);
