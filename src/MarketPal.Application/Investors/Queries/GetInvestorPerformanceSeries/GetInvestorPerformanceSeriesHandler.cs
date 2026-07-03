using MarketPal.Application.Common;
using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Investors.Dtos;
using MediatR;

namespace MarketPal.Application.Investors.Queries.GetInvestorPerformanceSeries;

public class GetInvestorPerformanceSeriesHandler(
    InvestorSlugResolver slugResolver,
    IFilerPerformancePointRepository pointRepo)
    : IRequestHandler<GetInvestorPerformanceSeriesQuery, GetInvestorPerformanceSeriesResult>
{
    public async Task<GetInvestorPerformanceSeriesResult> Handle(
        GetInvestorPerformanceSeriesQuery request, CancellationToken ct)
    {
        var ctx = await slugResolver.ResolveAsync(request.Slug, ct);
        if (ctx is null) return new GetInvestorPerformanceSeriesResult(false, null);

        var rows = await pointRepo.GetByFilerIdAsync(ctx.Filer.Id, ct);

        var points = PerformanceSeriesBuilder.Build(
            rows.Select(r => (r.Year, r.Quarter, r.ReturnPct, r.VsSpyPct)));

        return new GetInvestorPerformanceSeriesResult(true, new PerformanceSeriesDto(points));
    }
}
