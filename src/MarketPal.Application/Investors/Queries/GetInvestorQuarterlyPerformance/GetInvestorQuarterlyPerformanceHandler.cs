using MarketPal.Application.Common;
using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Investors.Dtos;
using MediatR;

namespace MarketPal.Application.Investors.Queries.GetInvestorQuarterlyPerformance;

public class GetInvestorQuarterlyPerformanceHandler(
    InvestorSlugResolver slugResolver,
    IFilerPerformancePointRepository pointRepo)
    : IRequestHandler<GetInvestorQuarterlyPerformanceQuery, GetInvestorQuarterlyPerformanceResult>
{
    public async Task<GetInvestorQuarterlyPerformanceResult> Handle(
        GetInvestorQuarterlyPerformanceQuery request, CancellationToken ct)
    {
        var ctx = await slugResolver.ResolveAsync(request.Slug, ct);
        if (ctx is null) return new GetInvestorQuarterlyPerformanceResult(false, null);

        var rows = await pointRepo.GetByFilerIdAsync(ctx.Filer.Id, ct);

        // Same sanity filter as the cumulative series: quarters missing either
        // value or with FMP inflow-as-return artifacts are dropped.
        var points = rows
            .Where(r => r.ReturnPct is not null && r.VsSpyPct is not null
                && Math.Abs(r.ReturnPct.Value) <= PerformanceSeriesBuilder.MaxSaneQuarterlyReturnPct)
            .OrderBy(r => r.Year).ThenBy(r => r.Quarter)
            .Select(r => new QuarterlyPerformancePointDto(
                Year: r.Year,
                Quarter: r.Quarter,
                Label: InvestorsMapper.FormatQuarterLabel(r.Year, r.Quarter),
                ReturnPct: Math.Round(r.ReturnPct!.Value, 2),
                SpyReturnPct: Math.Round(r.ReturnPct.Value - r.VsSpyPct!.Value, 2)))
            .ToList();

        return new GetInvestorQuarterlyPerformanceResult(true, new QuarterlyPerformanceDto(points));
    }
}
