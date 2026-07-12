using MediatR;

namespace MarketPal.Application.DataImport.Commands.ImportSymbolChanges;

/// <summary>
/// Pulls FMP's full ticker-rename feed into `market.symbol_changes` (append-only —
/// renames don't un-happen, so only new pairs are inserted). The SymbolChangeResolver
/// then reads renames from the DB instead of re-fetching ~5k entries every sync.
/// Idempotent; run on a schedule (job: import-symbol-changes).
/// </summary>
/// <param name="Limit">
/// How many most-recent renames to pull from FMP. Default 10000 fetches the ENTIRE
/// history (back to 1969, ~5.4k rows — verified to return the full set with decades of
/// headroom), so a missed run can never drop old renames. The import is append-only +
/// deduped, so re-pulling the whole list every run is idempotent and cheap.
/// NOTE: you cannot "remove" the limit — FMP's stable /symbol-change collapses to only
/// the ~100 most-recent rows when no limit is passed; a high limit is how you get all.
/// </param>
public record ImportSymbolChangesCommand(int Limit = 10000) : IRequest<ImportSymbolChangesResult>;

public record ImportSymbolChangesResult(int Fetched, int Inserted);
