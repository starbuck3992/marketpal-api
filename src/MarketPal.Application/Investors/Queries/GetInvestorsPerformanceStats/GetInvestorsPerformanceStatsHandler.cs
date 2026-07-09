using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Investors.Dtos;
using MarketPal.Domain.Investors;
using MediatR;

namespace MarketPal.Application.Investors.Queries.GetInvestorsPerformanceStats;

public class GetInvestorsPerformanceStatsHandler(
    IFilerPerformanceRepository performanceRepo)
    : IRequestHandler<GetInvestorsPerformanceStatsQuery, PerformanceStatsDto>
{
    public async Task<PerformanceStatsDto> Handle(
        GetInvestorsPerformanceStatsQuery request, CancellationToken ct)
    {
        var rows = await performanceRepo.GetForAggregateFilersAsync(ct);

        return new PerformanceStatsDto(
        [
            Stat("1Y", rows, p => p.PerfVsSpy1Year),
            Stat("3Y", rows, p => p.PerfVsSpy3Year),
            Stat("5Y", rows, p => p.PerfVsSpy5Year),
            Stat("SinceInception", rows, p => p.PerfVsSpySinceInception),
        ]);
    }

    private static PerformanceBeatStatDto Stat(
        string period, List<FilerPerformance> rows, Func<FilerPerformance, decimal?> selector)
    {
        var withData = rows.Select(selector).Where(v => v.HasValue).ToList();
        return new PerformanceBeatStatDto(
            Period: period,
            Beating: withData.Count(v => v!.Value > 0),
            Total: withData.Count);
    }
}
