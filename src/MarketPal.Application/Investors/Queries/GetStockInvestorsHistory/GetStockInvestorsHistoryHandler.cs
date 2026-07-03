using MarketPal.Application.Common;
using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Investors.Dtos;
using MediatR;

namespace MarketPal.Application.Investors.Queries.GetStockInvestorsHistory;

public class GetStockInvestorsHistoryHandler(
    IStockRepository stockRepo,
    IStockQuoteRepository quoteRepo,
    IFilerHoldingRepository holdingRepo)
    : IRequestHandler<GetStockInvestorsHistoryQuery, StockInvestorsHistoryDto?>
{
    public async Task<StockInvestorsHistoryDto?> Handle(GetStockInvestorsHistoryQuery request, CancellationToken ct)
    {
        var ticker = request.Ticker.Trim().ToUpperInvariant();
        if (ticker.Length == 0) return null;

        var map = await stockRepo.GetTickerIdMapAsync([ticker], ct);
        Guid? stockId = map.TryGetValue(ticker, out var id) ? id : null;

        var rows = await holdingRepo.GetOwnershipHistoryAsync(stockId, ticker, ct);

        // Unknown ticker: not in our stocks table and never reported in any 13F.
        // A known ticker that was simply never held returns 200 with empty points.
        if (stockId is null && rows.Count == 0) return null;

        // Current shares outstanding applied to every quarter — a split in the
        // window skews older points, acceptable for a trend display.
        var sharesOutstanding = await GetSharesOutstandingAsync(stockId, ct);

        var points = rows
            .Select(r => new StockInvestorsHistoryPointDto(
                Year: r.Year,
                Quarter: r.Quarter,
                Label: InvestorsMapper.FormatQuarterLabel(r.Year, r.Quarter),
                HoldersCount: r.HoldersCount,
                TotalShares: r.TotalShares,
                TotalValueUsd: r.TotalValueUsd,
                PctHeldByInstitutions: OwnershipCalculator.Pct(r.TotalShares, sharesOutstanding)))
            .ToList();

        return new StockInvestorsHistoryDto(ticker, points);
    }

    private async Task<decimal?> GetSharesOutstandingAsync(Guid? stockId, CancellationToken ct)
    {
        if (stockId is null) return null;
        var quotes = await quoteRepo.GetByStockIdsAsync([stockId.Value], ct);
        return quotes.FirstOrDefault()?.SharesOutstanding;
    }
}
