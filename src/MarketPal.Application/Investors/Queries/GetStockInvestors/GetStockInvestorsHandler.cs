using MarketPal.Application.Common;
using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Investors.Dtos;
using MediatR;

namespace MarketPal.Application.Investors.Queries.GetStockInvestors;

public class GetStockInvestorsHandler(
    IStockRepository stockRepo,
    IStockQuoteRepository quoteRepo,
    IFilerHoldingRepository holdingRepo,
    IPersonRepository personRepo)
    : IRequestHandler<GetStockInvestorsQuery, StockInvestorsDto?>
{
    public async Task<StockInvestorsDto?> Handle(GetStockInvestorsQuery request, CancellationToken ct)
    {
        var ticker = request.Ticker.Trim().ToUpperInvariant();
        if (ticker.Length == 0) return null;

        var latest = await holdingRepo.GetGloballyLatestQuarterAsync(ct);
        if (latest is null) return null;

        var stockId = await ResolveStockIdAsync(ticker, ct);
        var (year, quarter) = latest.Value;
        var positions = await holdingRepo.GetForStockAsync(stockId, ticker, year, quarter, ct);

        if (positions.Count == 0)
            return new StockInvestorsDto(year, quarter, null, []);

        var sharesOutstanding = await GetSharesOutstandingAsync(stockId, ct);

        var filerIds = positions
            .Where(p => p.Filer is not null)
            .Select(p => p.Filer!.Id)
            .Distinct()
            .ToList();

        var personLookup = await personRepo.GetByPrimaryFilerIdsAsync(filerIds, ct);

        var investors = positions
            .Where(p => p.Filer is not null)
            .Select(p =>
            {
                var person = personLookup[p.Filer!.Id].FirstOrDefault();
                var refDto = InvestorsMapper.ToRefDto(p.Filer, person);
                return new StockInvestorPositionDto(
                    Slug: refDto.Slug,
                    Kind: refDto.Kind,
                    DisplayName: refDto.DisplayName,
                    FilerName: refDto.FilerName,
                    Style: person?.Style,
                    StyleLabel: person?.StyleLabel,
                    Shares: p.Shares,
                    ValueUsd: p.ValueUsd,
                    WeightPct: p.WeightPct,
                    SharesDelta: p.SharesDelta,
                    Action: p.Action,
                    IsNew: p.IsNew,
                    IsSoldOut: p.IsSoldOut,
                    FirstAddedQuarter: p.FirstAddedQuarter,
                    OwnershipPct: OwnershipCalculator.Pct(p.Shares, sharesOutstanding));
            })
            .ToList();

        var pctHeldByInstitutions = OwnershipCalculator.Pct(positions.Sum(p => p.Shares), sharesOutstanding);

        return new StockInvestorsDto(year, quarter, pctHeldByInstitutions, investors);
    }

    private async Task<Guid?> ResolveStockIdAsync(string ticker, CancellationToken ct)
    {
        var map = await stockRepo.GetTickerIdMapAsync([ticker], ct);
        return map.TryGetValue(ticker, out var id) ? id : null;
    }

    private async Task<decimal?> GetSharesOutstandingAsync(Guid? stockId, CancellationToken ct)
    {
        if (stockId is null) return null;
        var quotes = await quoteRepo.GetByStockIdsAsync([stockId.Value], ct);
        return quotes.FirstOrDefault()?.SharesOutstanding;
    }
}
