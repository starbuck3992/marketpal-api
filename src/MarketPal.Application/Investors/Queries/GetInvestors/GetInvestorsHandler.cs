using Gridify;
using Gridify.Syntax;
using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Investors.Dtos;
using MarketPal.Domain.Investors;
using MediatR;

namespace MarketPal.Application.Investors.Queries.GetInvestors;

public class GetInvestorsHandler(
    IFilerRepository filerRepo,
    IPersonRepository personRepo,
    IFilerHoldingRepository holdingRepo,
    IFilerPerformancePointRepository performancePointRepo,
    IGridifyMapper<Filer> gridifyMapper)
    : IRequestHandler<GetInvestorsQuery, GetInvestorsResult>
{
    private const int TopPositionsCount = 5;

    public async Task<GetInvestorsResult> Handle(GetInvestorsQuery request, CancellationToken ct)
    {
        NormalizeGridQuery(request.Grid);

        List<Filer> filers;
        int total;
        try
        {
            (filers, total) = await filerRepo.GetListAsync(request.Featured, request.Tracked, request.Grid, gridifyMapper, ct);
        }
        catch (GridifyFilteringException ex)
        {
            return new GetInvestorsResult(false, ex.Message, null);
        }
        catch (GridifyMapperException ex)
        {
            return new GetInvestorsResult(false, ex.Message, null);
        }

        if (filers.Count == 0)
            return new GetInvestorsResult(true, null, new PagedListDto<InvestorListItemDto>([], request.Grid.Page, request.Grid.PageSize, total, 0));

        var filerIds = filers.Select(f => f.Id).ToList();
        var personLookup = await personRepo.GetByPrimaryFilerIdsAsync(filerIds, ct);
        // Slim callers (e.g. the track-record scatter) skip the two expensive holdings
        // aggregations; the enriched fields simply come back null/empty.
        var quarterSums = request.Slim
            ? []
            : await holdingRepo.GetQuarterValueSumsAsync(filerIds, ct);
        var topPositions = request.Slim
            ? []
            : await holdingRepo.GetTopPositionsAsync(filerIds, TopPositionsCount, ct);
        // Track record from the FULL performance history, not the truncated holdings window.
        var quarterRanges = await performancePointRepo.GetQuarterRangeByFilerIdsAsync(filerIds, ct);

        var sumsByFiler = quarterSums.ToLookup(s => s.FilerId);
        var topByFiler = topPositions.ToLookup(t => t.FilerId);

        var items = filers
            .Select(f => MapItem(
                f, personLookup[f.Id].FirstOrDefault(), sumsByFiler[f.Id], topByFiler[f.Id],
                quarterRanges.TryGetValue(f.Id, out var range) ? range : null))
            .ToList();
        var totalPages = total > 0 ? (int)Math.Ceiling(total / (double)request.Grid.PageSize) : 0;

        return new GetInvestorsResult(true, null, new PagedListDto<InvestorListItemDto>(items, request.Grid.Page, request.Grid.PageSize, total, totalPages));
    }

    private static InvestorListItemDto MapItem(
        Filer filer,
        Person? person,
        IEnumerable<(Guid FilerId, int Year, int Quarter, decimal TotalValueUsd)> quarterSums,
        IEnumerable<FilerTopPositionRow> topPositions,
        (int MinIndex, int MaxIndex)? quarterRange)
    {
        var refDto = InvestorsMapper.ToRefDto(filer, person);
        var (changeQoQPct, changeYoYPct) = ComputeQuarterStats(quarterSums);
        var trackRecordYears = quarterRange is { } r ? (r.MaxIndex - r.MinIndex) / 4m : (decimal?)null;

        return new InvestorListItemDto(
            Slug: refDto.Slug,
            Kind: refDto.Kind,
            DisplayName: refDto.DisplayName,
            FilerName: refDto.FilerName,
            Style: person?.Style,
            StyleLabel: person?.StyleLabel,
            PhotoUrl: person?.PhotoUrl,
            AssetsUnderManagement: filer.AssetsUnderManagement,
            PositionsCount: filer.Performance?.PositionsCount,
            Performance1Year: filer.Performance?.Performance1Year,
            LastQuarter: filer.LastQuarter ?? filer.Performance?.LastQuarter,
            PortfolioValueUsd: filer.Performance?.MarketValue,
            ChangeQoQPct: changeQoQPct,
            ChangeYoYPct: changeYoYPct,
            PerfVsSpySinceInception: filer.Performance?.PerfVsSpySinceInception,
            TrackRecordYears: trackRecordYears,
            TopPositions: topPositions
                .Select(t => new InvestorTopPositionDto(t.Ticker, t.NameOfIssuer, t.LogoUrl, t.WeightPct))
                .ToList());
    }

    /// <summary>
    /// QoQ / YoY portfolio-value change from per-quarter value sums. Quarters are
    /// indexed as year*4+quarter so "previous" (idx-1) and "a year back" (idx-4)
    /// survive year boundaries; a missing or zero comparison quarter → null.
    /// (Track record length is derived separately from the full performance history.)
    /// </summary>
    private static (decimal? QoQ, decimal? YoY) ComputeQuarterStats(
        IEnumerable<(Guid FilerId, int Year, int Quarter, decimal TotalValueUsd)> quarterSums)
    {
        var byIndex = quarterSums.ToDictionary(s => s.Year * 4 + s.Quarter, s => s.TotalValueUsd);
        if (byIndex.Count == 0) return (null, null);

        var latest = byIndex.Keys.Max();

        return (
            PctChange(byIndex, latest, latest - 1),
            PctChange(byIndex, latest, latest - 4));
    }

    private static decimal? PctChange(Dictionary<int, decimal> byIndex, int currentIdx, int previousIdx)
    {
        if (!byIndex.TryGetValue(previousIdx, out var previous) || previous == 0)
            return null;
        return Math.Round((byIndex[currentIdx] - previous) / previous * 100m, 2);
    }

    private static void NormalizeGridQuery(GridifyQuery grid)
    {
        grid.Page = Math.Max(1, grid.Page);
        grid.PageSize = Math.Clamp(grid.PageSize == 0 ? 50 : grid.PageSize, 1, 100);
    }
}
