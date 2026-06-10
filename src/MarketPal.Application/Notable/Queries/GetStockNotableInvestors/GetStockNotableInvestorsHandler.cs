using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Notable.Dtos;
using MediatR;

namespace MarketPal.Application.Notable.Queries.GetStockNotableInvestors;

public class GetStockNotableInvestorsHandler(
    IStockRepository stockRepo,
    IInvestorPortfolioRepository portfolioRepo)
    : IRequestHandler<GetStockNotableInvestorsQuery, StockNotableInvestorsDto?>
{
    public async Task<StockNotableInvestorsDto?> Handle(
        GetStockNotableInvestorsQuery request, CancellationToken ct)
    {
        var ticker = request.Ticker.Trim().ToUpper();
        if (ticker.Length == 0) return null;

        var latest = await portfolioRepo.GetGloballyLatestQuarterAsync(ct);
        if (latest is null) return null;

        var stockId = await ResolveStockIdAsync(ticker, ct);
        var (year, quarter) = latest.Value;
        var positions = await portfolioRepo.GetForStockAsync(stockId, ticker, year, quarter, ct);

        var investors = positions
            .Where(p => !p.IsSoldOut && p.NotableInvestor is not null)
            .Select(p => new StockNotableInvestorPositionDto(
                Slug: p.NotableInvestor!.Slug,
                Name: p.NotableInvestor.Name,
                FundName: p.NotableInvestor.FundName,
                Style: p.NotableInvestor.Style,
                StyleLabel: p.NotableInvestor.StyleLabel,
                AvatarColor: p.NotableInvestor.AvatarColor,
                Shares: p.Shares,
                ValueUsd: p.ValueUsd,
                WeightPct: p.WeightPct,
                ChangeQoQPct: p.ChangeQoQPct,
                IsNew: p.IsNew,
                IsSoldOut: p.IsSoldOut,
                FirstAddedQuarter: p.FirstAddedQuarter
            ))
            .ToList();

        return new StockNotableInvestorsDto(year, quarter, investors);
    }

    private async Task<Guid?> ResolveStockIdAsync(string ticker, CancellationToken ct)
    {
        var map = await stockRepo.GetTickerIdMapAsync([ticker], ct);
        return map.TryGetValue(ticker, out var id) ? id : null;
    }
}
