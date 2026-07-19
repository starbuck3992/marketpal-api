using FluentAssertions;
using Gridify;
using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Investors.Mappers;
using MarketPal.Application.Investors.Queries.GetInvestors;
using MarketPal.Domain.Investors;
using Moq;

namespace MarketPal.Application.Tests.Investors;

public class GetInvestorsHandlerTests
{
    private readonly Mock<IFilerRepository> _filerRepo = new();
    private readonly Mock<IPersonRepository> _personRepo = new();
    private readonly Mock<IFilerHoldingRepository> _holdingRepo = new();
    private readonly Mock<IFilerPerformancePointRepository> _perfPointRepo = new();

    private GetInvestorsHandler CreateHandler() =>
        new(_filerRepo.Object, _personRepo.Object, _holdingRepo.Object, _perfPointRepo.Object, new FilerListGridifyMapper());

    private static Filer CreateFiler(string slug, decimal? marketValue = null, decimal? perfVsSpy = null) => new()
    {
        Id = Guid.NewGuid(),
        Cik = "0001067983",
        Slug = slug,
        Name = slug,
        Performance = new FilerPerformance
        {
            MarketValue = marketValue,
            PerfVsSpySinceInception = perfVsSpy,
        },
    };

    private void SetupPage(
        List<Filer> filers,
        List<(Guid FilerId, int Year, int Quarter, decimal TotalValueUsd)>? quarterSums = null,
        List<FilerTopPositionRow>? topPositions = null,
        Dictionary<Guid, (int MinIndex, int MaxIndex)>? quarterRanges = null)
    {
        _filerRepo
            .Setup(r => r.GetListAsync(It.IsAny<bool>(), It.IsAny<bool>(), It.IsAny<GridifyQuery>(),
                It.IsAny<IGridifyMapper<Filer>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((filers, filers.Count));
        _personRepo
            .Setup(r => r.GetByPrimaryFilerIdsAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Person>().ToLookup(p => p.PrimaryFilerId));
        _holdingRepo
            .Setup(r => r.GetQuarterValueSumsAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(quarterSums ?? []);
        _holdingRepo
            .Setup(r => r.GetTopPositionsAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(topPositions ?? []);
        _perfPointRepo
            .Setup(r => r.GetQuarterRangeByFilerIdsAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(quarterRanges ?? []);
    }

    private static int Idx(int year, int quarter) => year * 4 + quarter;

    [Fact]
    public async Task EnrichesItems_QoQYoYTrackRecordAndTopPositions()
    {
        var filer = CreateFiler("berkshire-hathaway", marketValue: 263_000_000_000m, perfVsSpy: 45.2m);
        SetupPage(
            [filer],
            quarterSums:
            [
                (filer.Id, 2020, 1, 100_000m), // earliest — 6 years before 2026 Q1
                (filer.Id, 2025, 1, 200_000m), // 4 quarters back (YoY base)
                (filer.Id, 2025, 4, 250_000m), // previous quarter (QoQ base)
                (filer.Id, 2026, 1, 300_000m), // latest
            ],
            topPositions:
            [
                new FilerTopPositionRow(filer.Id, "AAPL", "APPLE INC", "https://img/AAPL.png", 25.5m),
                new FilerTopPositionRow(filer.Id, "KO", "COCA COLA CO", null, 10.1m),
            ],
            // Track record spans the full performance history (Q1 2000 → Q1 2026 = 26y),
            // independent of the truncated holdings window above.
            quarterRanges: new() { [filer.Id] = (Idx(2000, 1), Idx(2026, 1)) });

        var result = await CreateHandler().Handle(
            new GetInvestorsQuery(true, new GridifyQuery()), CancellationToken.None);

        result.ValidGridQuery.Should().BeTrue();
        var item = result.List!.Items.Single();

        item.PortfolioValueUsd.Should().Be(263_000_000_000m);
        item.PerfVsSpySinceInception.Should().Be(45.2m);
        item.ChangeQoQPct.Should().Be(20m);    // 300k vs 250k
        item.ChangeYoYPct.Should().Be(50m);    // 300k vs 200k
        item.TrackRecordYears.Should().Be(26m); // Q1 2000 → Q1 2026, from performance history
        item.TopPositions.Should().HaveCount(2);
        item.TopPositions[0].Ticker.Should().Be("AAPL");
        item.TopPositions[0].WeightPct.Should().Be(25.5m);
    }

    [Fact]
    public async Task MissingComparisonQuarters_LeaveChangesNull()
    {
        var filer = CreateFiler("new-fund");
        SetupPage(
            [filer],
            quarterSums: [(filer.Id, 2026, 1, 300_000m)], // single quarter — nothing to compare
            quarterRanges: new() { [filer.Id] = (Idx(2026, 1), Idx(2026, 1)) }); // single quarter of history

        var result = await CreateHandler().Handle(
            new GetInvestorsQuery(true, new GridifyQuery()), CancellationToken.None);

        var item = result.List!.Items.Single();
        item.ChangeQoQPct.Should().BeNull();
        item.ChangeYoYPct.Should().BeNull();
        item.TrackRecordYears.Should().Be(0m);
        item.TopPositions.Should().BeEmpty();
    }

    [Fact]
    public async Task NoHoldingsData_AllEnrichmentNullOrEmpty()
    {
        var filer = CreateFiler("empty-fund");
        SetupPage([filer]);

        var result = await CreateHandler().Handle(
            new GetInvestorsQuery(true, new GridifyQuery()), CancellationToken.None);

        var item = result.List!.Items.Single();
        item.ChangeQoQPct.Should().BeNull();
        item.ChangeYoYPct.Should().BeNull();
        item.TrackRecordYears.Should().BeNull();
        item.TopPositions.Should().BeEmpty();
    }

    [Fact]
    public async Task YearBoundary_QoQComparesQ4ToQ1()
    {
        var filer = CreateFiler("boundary-fund");
        SetupPage(
            [filer],
            quarterSums:
            [
                (filer.Id, 2025, 4, 100_000m),
                (filer.Id, 2026, 1, 110_000m),
            ]);

        var result = await CreateHandler().Handle(
            new GetInvestorsQuery(true, new GridifyQuery()), CancellationToken.None);

        result.List!.Items.Single().ChangeQoQPct.Should().Be(10m);
    }

    [Fact]
    public async Task EmptyPage_SkipsBatchQueries()
    {
        SetupPage([]);

        var result = await CreateHandler().Handle(
            new GetInvestorsQuery(true, new GridifyQuery()), CancellationToken.None);

        result.List!.Items.Should().BeEmpty();
        _holdingRepo.Verify(
            r => r.GetTopPositionsAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<int>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }
}
