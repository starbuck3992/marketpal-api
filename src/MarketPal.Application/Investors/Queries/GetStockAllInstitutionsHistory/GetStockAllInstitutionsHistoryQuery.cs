using MarketPal.Application.Investors.Dtos;
using MediatR;

namespace MarketPal.Application.Investors.Queries.GetStockAllInstitutionsHistory;

/// <summary>
/// Per-quarter ALL-institutions ownership trend for a stock, from the FMP
/// symbol-positions-summary aggregate (investors.stock_positions_summaries) — not just the
/// tracked/featured filers. Reuses <see cref="StockInvestorsHistoryDto"/> so the FE chart is
/// identical; only the data source (and a truer OwnershipPercent) differs.
/// </summary>
public record GetStockAllInstitutionsHistoryQuery(string Ticker)
    : IRequest<StockInvestorsHistoryDto?>;
