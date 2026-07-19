using FluentAssertions;
using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Investors.Queries.GetInvestorsPerformanceStats;
using MarketPal.Domain.Investors;
using Moq;

namespace MarketPal.Application.Tests.Investors;

public class GetInvestorsPerformanceStatsHandlerTests
{
    private readonly Mock<IFilerPerformanceRepository> _performanceRepo = new();

    private static FilerPerformance Perf(decimal? vs1y, decimal? vs5y) => new()
    {
        PerfVsSpy1Year = vs1y,
        PerfVsSpy5Year = vs5y,
    };

    [Fact]
    public async Task CountsBeatersPerHorizon_ExcludingMissingData()
    {
        _performanceRepo
            .Setup(r => r.GetForAggregateFilersAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(
            [
                Perf(vs1y: 8.1m, vs5y: -12.1m),   // beats 1Y, lags 5Y
                Perf(vs1y: -3.0m, vs5y: 25.0m),   // lags 1Y, beats 5Y
                Perf(vs1y: 0m, vs5y: null),       // exactly index 1Y (not "beating"), no 5Y data
                Perf(vs1y: null, vs5y: null),     // young filer — counts nowhere
            ]);

        var handler = new GetInvestorsPerformanceStatsHandler(_performanceRepo.Object);
        var result = await handler.Handle(new GetInvestorsPerformanceStatsQuery(), CancellationToken.None);

        var oneYear = result.Horizons.Single(h => h.Period == "1Y");
        oneYear.Beating.Should().Be(1);
        oneYear.Total.Should().Be(3);   // the all-null filer is excluded

        var fiveYear = result.Horizons.Single(h => h.Period == "5Y");
        fiveYear.Beating.Should().Be(1);
        fiveYear.Total.Should().Be(2);

        result.Horizons.Select(h => h.Period).Should().Equal("1Y", "3Y", "5Y", "SinceInception");
    }

    [Fact]
    public async Task NoData_ReturnsZeroTotals()
    {
        _performanceRepo
            .Setup(r => r.GetForAggregateFilersAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        var handler = new GetInvestorsPerformanceStatsHandler(_performanceRepo.Object);
        var result = await handler.Handle(new GetInvestorsPerformanceStatsQuery(), CancellationToken.None);

        result.Horizons.Should().AllSatisfy(h =>
        {
            h.Beating.Should().Be(0);
            h.Total.Should().Be(0);
        });
    }
}
