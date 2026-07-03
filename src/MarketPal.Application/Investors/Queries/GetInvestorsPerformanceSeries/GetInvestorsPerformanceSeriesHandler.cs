using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Investors.Dtos;
using MediatR;

namespace MarketPal.Application.Investors.Queries.GetInvestorsPerformanceSeries;

public class GetInvestorsPerformanceSeriesHandler(
    IFilerPerformancePointRepository pointRepo)
    : IRequestHandler<GetInvestorsPerformanceSeriesQuery, PerformanceSeriesDto>
{
    public async Task<PerformanceSeriesDto> Handle(
        GetInvestorsPerformanceSeriesQuery request, CancellationToken ct)
    {
        var rows = await pointRepo.GetForFeaturedFilersAsync(ct);

        // Equal-weighted: each quarter's return is the plain mean over the filers
        // that reported that quarter (early quarters cover fewer filers by nature).
        var quarters = rows
            .Where(r => r.ReturnPct is not null && r.VsSpyPct is not null)
            .GroupBy(r => (r.Year, r.Quarter))
            .Select(g => (
                g.Key.Year,
                g.Key.Quarter,
                ReturnPct: (decimal?)g.Average(r => r.ReturnPct!.Value),
                VsSpyPct: (decimal?)g.Average(r => r.VsSpyPct!.Value)));

        return new PerformanceSeriesDto(PerformanceSeriesBuilder.Build(quarters));
    }
}
