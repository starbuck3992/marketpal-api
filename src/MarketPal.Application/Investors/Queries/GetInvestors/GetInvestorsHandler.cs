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
            (filers, total) = await filerRepo.GetListAsync(request.Featured, request.Grid, gridifyMapper, ct);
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
        var quarterSums = await holdingRepo.GetQuarterValueSumsAsync(filerIds, ct);
        var topPositions = await holdingRepo.GetTopPositionsAsync(filerIds, TopPositionsCount, ct);

        var sumsByFiler = quarterSums.ToLookup(s => s.FilerId);
        var topByFiler = topPositions.ToLookup(t => t.FilerId);

        var items = filers
            .Select(f => MapItem(f, personLookup[f.Id].FirstOrDefault(), sumsByFiler[f.Id], topByFiler[f.Id]))
            .ToList();
        var totalPages = total > 0 ? (int)Math.Ceiling(total / (double)request.Grid.PageSize) : 0;

        return new GetInvestorsResult(true, null, new PagedListDto<InvestorListItemDto>(items, request.Grid.Page, request.Grid.PageSize, total, totalPages));
    }

    private static InvestorListItemDto MapItem(
        Filer filer,
        Person? person,
        IEnumerable<(Guid FilerId, int Year, int Quarter, decimal TotalValueUsd)> quarterSums,
        IEnumerable<FilerTopPositionRow> topPositions)
    {
        var refDto = InvestorsMapper.ToRefDto(filer, person);
        var (changeQoQPct, changeYoYPct, trackRecordYears) = ComputeQuarterStats(quarterSums);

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
    /// QoQ / YoY portfolio-value change and track record from per-quarter value sums.
    /// Quarters are indexed as year*4+quarter so "previous" (idx-1) and "a year back"
    /// (idx-4) survive year boundaries; a missing or zero comparison quarter → null.
    /// </summary>
    private static (decimal? QoQ, decimal? YoY, decimal? TrackRecordYears) ComputeQuarterStats(
        IEnumerable<(Guid FilerId, int Year, int Quarter, decimal TotalValueUsd)> quarterSums)
    {
        var byIndex = quarterSums.ToDictionary(s => s.Year * 4 + s.Quarter, s => s.TotalValueUsd);
        if (byIndex.Count == 0) return (null, null, null);

        var latest = byIndex.Keys.Max();
        var earliest = byIndex.Keys.Min();

        return (
            PctChange(byIndex, latest, latest - 1),
            PctChange(byIndex, latest, latest - 4),
            (latest - earliest) / 4m);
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
