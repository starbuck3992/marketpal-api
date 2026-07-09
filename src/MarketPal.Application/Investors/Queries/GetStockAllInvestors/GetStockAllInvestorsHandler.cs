using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.DataImport.Commands.ImportStockHolders;
using MarketPal.Application.Investors.Dtos;
using MarketPal.Domain.Investors;
using MediatR;

namespace MarketPal.Application.Investors.Queries.GetStockAllInvestors;

public class GetStockAllInvestorsHandler(
    IStockRepository stockRepo,
    IFilerHoldingRepository holdingRepo,
    IStockHolderRepository stockHolderRepo,
    IStockPositionsSummaryRepository summaryRepo,
    IFilerRepository filerRepo,
    IPersonRepository personRepo,
    ISender sender)
    : IRequestHandler<GetStockAllInvestorsQuery, GetStockAllInvestorsResult>
{
    private const int MarkerRetryDays = 3;

    public async Task<GetStockAllInvestorsResult> Handle(GetStockAllInvestorsQuery request, CancellationToken ct)
    {
        var ticker = request.Ticker.Trim().ToUpperInvariant();
        if (ticker.Length == 0) return new GetStockAllInvestorsResult(false, null);

        // Same quarter the curated tab shows, so the two views stay comparable.
        var latest = await holdingRepo.GetGloballyLatestQuarterAsync(ct);
        if (latest is null) return new GetStockAllInvestorsResult(false, null);
        var (year, quarter) = latest.Value;

        var stockIdMap = await stockRepo.GetTickerIdMapAsync([ticker], ct);
        var stockKnown = stockIdMap.ContainsKey(ticker);

        // Lazy import: 13F data is immutable within a quarter, so the first request
        // pays the FMP fetch and everyone after reads the DB. The summary row doubles
        // as a "checked, no data" marker — its presence means don't re-hit FMP even
        // when the holder list came back empty. Gated to tickers we actually know:
        // otherwise any authenticated caller could burn FMP quota (and pollute the
        // marker table) by spamming garbage symbols. Pre-warmed exotic symbols
        // (cached but not in market.stocks) still serve from the DB below.
        // Markers expire after a few days: an empty result minted during an FMP
        // outage/throttle must not blank the stock for the whole quarter.
        var summary = await summaryRepo.GetAsync(ticker, year, quarter, ct);
        var markerExpired = summary is { InvestorsHolding: null }
            && summary.UpdatedAt < DateTime.UtcNow.AddDays(-MarkerRetryDays);
        if (stockKnown
            && (summary is null || markerExpired)
            && !await stockHolderRepo.ExistsForQuarterAsync(ticker, year, quarter, ct))
        {
            await sender.Send(new ImportStockHoldersCommand(ticker, year, quarter), ct);
            summary = await summaryRepo.GetAsync(ticker, year, quarter, ct);
        }

        var page = Math.Max(1, request.Page);
        var pageSize = Math.Clamp(request.PageSize == 0 ? 50 : request.PageSize, 1, 100);

        var (holders, total) = await stockHolderRepo.GetPagedAsync(ticker, year, quarter, page, pageSize, ct);

        if (!stockKnown && total == 0)
            return new GetStockAllInvestorsResult(false, null);
        var items = await MapWithTrackedLinksAsync(holders, ct);
        var totalPages = total > 0 ? (int)Math.Ceiling(total / (double)pageSize) : 0;

        return new GetStockAllInvestorsResult(true, new StockAllInvestorsDto(
            Year: year,
            Quarter: quarter,
            // An all-null row is the "checked, no data" marker — surface it as no summary.
            Summary: summary?.InvestorsHolding is null ? null : ToSummaryDto(summary!),
            Items: items,
            Page: page,
            PageSize: pageSize,
            TotalItems: total,
            TotalPages: totalPages));
    }

    private async Task<List<StockAllInvestorPositionDto>> MapWithTrackedLinksAsync(
        List<StockHolder> holders, CancellationToken ct)
    {
        // Flag holders that belong to the curated set and give them linking fields.
        var trackedCiks = holders.Select(h => h.Cik).Distinct().ToList();
        var trackedFilers = await filerRepo.GetTrackedByCiksAsync(trackedCiks, ct);
        var featuredFilers = trackedFilers.Values
            .Where(f => f.IsActive && f.IsFeatured)
            .ToDictionary(f => f.Cik);
        var personLookup = featuredFilers.Count > 0
            ? await personRepo.GetByPrimaryFilerIdsAsync(featuredFilers.Values.Select(f => f.Id).ToList(), ct)
            : null;

        // FMP occasionally returns a holder row with a blank investorName (Vanguard is a
        // frequent offender) — backfill the display name from the filer list by CIK so the
        // row shows a name instead of a "?" avatar.
        var blankCiks = holders
            .Where(h => string.IsNullOrWhiteSpace(h.InvestorName))
            .Select(h => h.Cik)
            .Distinct()
            .ToList();
        var nameByCik = blankCiks.Count > 0
            ? await filerRepo.GetNamesByCiksAsync(blankCiks, ct)
            : new Dictionary<string, string>();

        return holders.Select(h =>
        {
            InvestorRefDto? refDto = null;
            if (featuredFilers.TryGetValue(h.Cik, out var filer))
                refDto = InvestorsMapper.ToRefDto(filer, personLookup?[filer.Id].FirstOrDefault());

            var investorName = !string.IsNullOrWhiteSpace(h.InvestorName)
                ? h.InvestorName
                : nameByCik.GetValueOrDefault(h.Cik, h.InvestorName);

            return new StockAllInvestorPositionDto(
                Cik: h.Cik,
                InvestorName: investorName,
                Slug: refDto?.Slug,
                Kind: refDto?.Kind,
                DisplayName: refDto?.DisplayName,
                Shares: h.Shares,
                SharesDelta: h.SharesDelta,
                ValueUsd: h.ValueUsd,
                WeightPct: h.WeightPct,
                ChangeInWeightPct: h.ChangeInWeightPct,
                IsNew: h.IsNew,
                IsSoldOut: h.IsSoldOut,
                OwnershipPct: h.OwnershipPct,
                AvgPricePaid: h.AvgPricePaid,
                QuarterEndPrice: h.QuarterEndPrice,
                PutCallShare: h.PutCallShare);
        }).ToList();
    }

    private static StockPositionsSummaryDto ToSummaryDto(StockPositionsSummary s) => new(
        InvestorsHolding: s.InvestorsHolding,
        InvestorsHoldingChange: s.InvestorsHoldingChange,
        NumberOf13FShares: s.NumberOf13FShares,
        TotalInvested: s.TotalInvested,
        OwnershipPercent: s.OwnershipPercent,
        NewPositions: s.NewPositions,
        IncreasedPositions: s.IncreasedPositions,
        ClosedPositions: s.ClosedPositions,
        ReducedPositions: s.ReducedPositions,
        TotalCalls: s.TotalCalls,
        TotalPuts: s.TotalPuts,
        PutCallRatio: s.PutCallRatio);
}
