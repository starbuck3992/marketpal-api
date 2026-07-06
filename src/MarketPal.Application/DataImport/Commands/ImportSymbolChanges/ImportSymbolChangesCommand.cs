using MediatR;

namespace MarketPal.Application.DataImport.Commands.ImportSymbolChanges;

/// <summary>
/// Pulls FMP's full ticker-rename feed into `market.symbol_changes` (append-only —
/// renames don't un-happen, so only new pairs are inserted). The SymbolChangeResolver
/// then reads renames from the DB instead of re-fetching ~5k entries every sync.
/// Idempotent; run on a schedule (job: import-symbol-changes).
/// </summary>
/// <param name="Limit">
/// How many most-recent renames to pull from FMP. Default 250 is ample for the daily
/// append-only import; pass ~10000 for a one-time full-history seed (back to 1969).
/// </param>
public record ImportSymbolChangesCommand(int Limit = 250) : IRequest<ImportSymbolChangesResult>;

public record ImportSymbolChangesResult(int Fetched, int Inserted);
