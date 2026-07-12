using MediatR;

namespace MarketPal.Application.DataImport.Commands.ImportStockHolders;

/// <summary>
/// Imports ALL institutional holders of one stock for one quarter (plus the
/// positions summary) from FMP into investors.stock_holders. 13F data is immutable
/// within a quarter, so this runs once per (symbol, quarter) — triggered lazily by
/// the first read, or manually via admin. Re-running replaces the quarter's rows.
/// <paramref name="MaxPages"/> caps FMP calls (100 holders/page, largest first);
/// a hit cap is reported via <c>Truncated</c>, never silent.
/// </summary>
public record ImportStockHoldersCommand(
    string Symbol,
    int Year,
    int Quarter,
    int MaxPages = 30,
    // Refresh just the positions summary (1 FMP call), leaving cached holder rows
    // alone — heals summaries that failed during an FMP outage without re-paying
    // the full holder import.
    bool SummaryOnly = false) : IRequest<ImportStockHoldersResult>;

public record ImportStockHoldersResult(
    int HoldersImported,
    bool Truncated,
    bool SummaryFound);
