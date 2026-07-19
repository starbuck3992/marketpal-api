using FluentAssertions;
using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Investors.Queries.GetInvestorPerformanceSeries;
using MarketPal.Application.Investors.Queries.GetInvestorsPerformanceSeries;
using MarketPal.Application.Common;
using MarketPal.Domain.Investors;
using Moq;

namespace MarketPal.Application.Tests.Investors;

public class PerformanceSeriesTests
{
    private readonly Mock<IPersonRepository> _personRepo = new();
    private readonly Mock<IFilerRepository> _filerRepo = new();
    private readonly Mock<IFilerPerformancePointRepository> _pointRepo = new();

    private static Filer CreateFiler(string slug = "berkshire-hathaway") => new()
    {
        Id = Guid.NewGuid(),
        Cik = "0001067983",
        Slug = slug,
        Name = "Berkshire Hathaway Inc",
    };

    private static FilerPerformancePoint Point(
        Guid filerId, int year, int quarter, decimal? returnPct, decimal? vsSpyPct) => new()
    {
        FilerId = filerId,
        Year = year,
        Quarter = quarter,
        ReturnPct = returnPct,
        VsSpyPct = vsSpyPct,
    };

    private GetInvestorPerformanceSeriesHandler CreateInvestorHandler(Filer filer)
    {
        _personRepo
            .Setup(r => r.GetBySlugWithPrimaryFilerAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Person?)null);
        _filerRepo
            .Setup(r => r.GetBySlugWithPerformanceAsync(filer.Slug, It.IsAny<CancellationToken>()))
            .ReturnsAsync(filer);
        _personRepo
            .Setup(r => r.GetByPrimaryFilerIdAsync(filer.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        return new GetInvestorPerformanceSeriesHandler(
            new InvestorSlugResolver(_personRepo.Object, _filerRepo.Object),
            _pointRepo.Object);
    }

    [Fact]
    public async Task InvestorSeries_CompoundsCumulativeAndSpyReturns()
    {
        var filer = CreateFiler();
        _pointRepo
            .Setup(r => r.GetByFilerIdAsync(filer.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(
            [
                Point(filer.Id, 2025, 1, 10m, 2m), // investor +10%, spy +8%
                Point(filer.Id, 2025, 2, -5m, -10m), // investor -5%, spy +5%
            ]);

        var result = await CreateInvestorHandler(filer).Handle(
            new GetInvestorPerformanceSeriesQuery(filer.Slug), CancellationToken.None);

        result.InvestorFound.Should().BeTrue();
        var points = result.Series!.Points;
        points.Should().HaveCount(2);

        points[0].Label.Should().Be("Q1 2025");
        points[0].CumulativeReturnPct.Should().Be(10m);
        points[0].SpyCumulativeReturnPct.Should().Be(8m);

        // 1.10 × 0.95 = 1.045 → +4.5% ; spy 1.08 × 1.05 = 1.134 → +13.4%
        points[1].CumulativeReturnPct.Should().Be(4.5m);
        points[1].SpyCumulativeReturnPct.Should().Be(13.4m);
    }

    [Fact]
    public async Task InvestorSeries_SkipsQuartersMissingEitherValue()
    {
        var filer = CreateFiler();
        _pointRepo
            .Setup(r => r.GetByFilerIdAsync(filer.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(
            [
                Point(filer.Id, 2025, 1, 10m, 2m),
                Point(filer.Id, 2025, 2, null, 1m),  // no return → dropped
                Point(filer.Id, 2025, 3, 5m, null),  // no relative → dropped
                Point(filer.Id, 2025, 4, 20m, 0m),
            ]);

        var result = await CreateInvestorHandler(filer).Handle(
            new GetInvestorPerformanceSeriesQuery(filer.Slug), CancellationToken.None);

        var points = result.Series!.Points;
        points.Should().HaveCount(2);
        points.Select(p => p.Label).Should().Equal("Q1 2025", "Q4 2025");
        // 1.10 × 1.20 = 1.32 → +32%
        points[1].CumulativeReturnPct.Should().Be(32m);
    }

    [Fact]
    public async Task InsaneQuarterlyReturns_AreDroppedAndNeverOverflow()
    {
        var filer = CreateFiler();
        var points = new List<FilerPerformancePoint>
        {
            Point(filer.Id, 2020, 1, 10m, 2m),
            Point(filer.Id, 2020, 2, 9900m, 9895m), // FMP inflow-as-return garbage → dropped
            Point(filer.Id, 2020, 3, 5m, 1m),
        };
        // Even a long run of extreme-but-under-threshold quarters must not throw.
        for (var i = 0; i < 60; i++)
            points.Add(Point(filer.Id, 2021 + i / 4, i % 4 + 1, 299m, 0m));

        _pointRepo
            .Setup(r => r.GetByFilerIdAsync(filer.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(points);

        var result = await CreateInvestorHandler(filer).Handle(
            new GetInvestorPerformanceSeriesQuery(filer.Slug), CancellationToken.None);

        var series = result.Series!.Points;
        series.Select(p => p.Label).Should().NotContain("Q2 2020"); // garbage quarter dropped
        series.Should().NotBeEmpty();                               // and no OverflowException
    }

    [Fact]
    public async Task AggregateSeries_ExcludesOutlierFromMean()
    {
        var filerA = Guid.NewGuid();
        var filerB = Guid.NewGuid();
        _pointRepo
            .Setup(r => r.GetForAggregateFilersAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(
            [
                Point(filerA, 2025, 1, 10m, 2m),
                Point(filerB, 2025, 1, 5000m, 4990m), // must not poison the mean
            ]);

        var handler = new GetInvestorsPerformanceSeriesHandler(_pointRepo.Object);
        var result = await handler.Handle(new GetInvestorsPerformanceSeriesQuery(), CancellationToken.None);

        result.Points.Single().CumulativeReturnPct.Should().Be(10m); // A alone, not mean(10, 5000)
    }

    [Fact]
    public async Task UnknownSlug_ReturnsNotFound()
    {
        _personRepo
            .Setup(r => r.GetBySlugWithPrimaryFilerAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Person?)null);
        _filerRepo
            .Setup(r => r.GetBySlugWithPerformanceAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Filer?)null);

        var handler = new GetInvestorPerformanceSeriesHandler(
            new InvestorSlugResolver(_personRepo.Object, _filerRepo.Object),
            _pointRepo.Object);

        var result = await handler.Handle(
            new GetInvestorPerformanceSeriesQuery("nobody"), CancellationToken.None);

        result.InvestorFound.Should().BeFalse();
        result.Series.Should().BeNull();
    }

    [Fact]
    public async Task AggregateSeries_EqualWeightsFilersPerQuarter()
    {
        var filerA = Guid.NewGuid();
        var filerB = Guid.NewGuid();
        _pointRepo
            .Setup(r => r.GetForAggregateFilersAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(
            [
                // Q1: A +10 (vs +2), B +20 (vs +4) → mean +15, spy mean (8+16)/2 = 12
                Point(filerA, 2025, 1, 10m, 2m),
                Point(filerB, 2025, 1, 20m, 4m),
                // Q2: only A reported → mean is A alone
                Point(filerA, 2025, 2, 5m, 5m),
                // B has a null-return quarter that must not pollute the mean
                Point(filerB, 2025, 2, null, 3m),
            ]);

        var handler = new GetInvestorsPerformanceSeriesHandler(_pointRepo.Object);
        var result = await handler.Handle(new GetInvestorsPerformanceSeriesQuery(), CancellationToken.None);

        var points = result.Points;
        points.Should().HaveCount(2);

        points[0].CumulativeReturnPct.Should().Be(15m);
        points[0].SpyCumulativeReturnPct.Should().Be(12m);

        // Q2 investor: 1.15 × 1.05 = 1.2075 → +20.75% ; spy: 1.12 × 1.00 = 1.12 → +12%
        points[1].CumulativeReturnPct.Should().Be(20.75m);
        points[1].SpyCumulativeReturnPct.Should().Be(12m);
    }

    [Fact]
    public async Task QuarterlyPerformance_ReturnsPerQuarterReturnsWithDerivedSpy()
    {
        var filer = CreateFiler();
        _pointRepo
            .Setup(r => r.GetByFilerIdAsync(filer.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(
            [
                Point(filer.Id, 2025, 1, 10m, 2m),      // spy = 8
                Point(filer.Id, 2025, 2, null, 1m),     // dropped (no return)
                Point(filer.Id, 2025, 3, 9900m, 9895m), // dropped (outlier)
                Point(filer.Id, 2025, 4, -5m, -10m),    // spy = 5
            ]);
        _personRepo
            .Setup(r => r.GetBySlugWithPrimaryFilerAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Person?)null);
        _filerRepo
            .Setup(r => r.GetBySlugWithPerformanceAsync(filer.Slug, It.IsAny<CancellationToken>()))
            .ReturnsAsync(filer);
        _personRepo
            .Setup(r => r.GetByPrimaryFilerIdAsync(filer.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        var handler = new Application.Investors.Queries.GetInvestorQuarterlyPerformance.GetInvestorQuarterlyPerformanceHandler(
            new InvestorSlugResolver(_personRepo.Object, _filerRepo.Object), _pointRepo.Object);
        var result = await handler.Handle(
            new Application.Investors.Queries.GetInvestorQuarterlyPerformance.GetInvestorQuarterlyPerformanceQuery(filer.Slug),
            CancellationToken.None);

        result.InvestorFound.Should().BeTrue();
        var points = result.Data!.Points;
        points.Should().HaveCount(2);
        points[0].Label.Should().Be("Q1 2025");
        points[0].ReturnPct.Should().Be(10m);
        points[0].SpyReturnPct.Should().Be(8m);
        points[1].ReturnPct.Should().Be(-5m);
        points[1].SpyReturnPct.Should().Be(5m); // −5 − (−10)
    }

    [Fact]
    public async Task AggregateSeries_NoData_ReturnsEmptyPoints()
    {
        _pointRepo
            .Setup(r => r.GetForAggregateFilersAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        var handler = new GetInvestorsPerformanceSeriesHandler(_pointRepo.Object);
        var result = await handler.Handle(new GetInvestorsPerformanceSeriesQuery(), CancellationToken.None);

        result.Points.Should().BeEmpty();
    }
}
