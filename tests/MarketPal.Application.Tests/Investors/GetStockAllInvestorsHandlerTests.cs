using FluentAssertions;
using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.DataImport.Commands.ImportStockHolders;
using MarketPal.Application.Investors.Queries.GetStockAllInvestors;
using MarketPal.Domain.Investors;
using MediatR;
using Moq;

namespace MarketPal.Application.Tests.Investors;

public class GetStockAllInvestorsHandlerTests
{
    private readonly Mock<IStockRepository> _stockRepo = new();
    private readonly Mock<IFilerHoldingRepository> _holdingRepo = new();
    private readonly Mock<IStockHolderRepository> _stockHolderRepo = new();
    private readonly Mock<IStockPositionsSummaryRepository> _summaryRepo = new();
    private readonly Mock<IFilerRepository> _filerRepo = new();
    private readonly Mock<IPersonRepository> _personRepo = new();
    private readonly Mock<ISender> _sender = new();

    private const string TrackedCik = "0001067983";

    private GetStockAllInvestorsHandler CreateHandler() =>
        new(_stockRepo.Object, _holdingRepo.Object, _stockHolderRepo.Object,
            _summaryRepo.Object, _filerRepo.Object, _personRepo.Object, _sender.Object);

    private static StockHolder Holder(string cik, string name, decimal valueUsd) => new()
    {
        Symbol = "AAPL",
        Year = 2026,
        Quarter = 1,
        Cik = cik,
        InvestorName = name,
        Cusip = "037833100",
        PutCallShare = "SHARE",
        Shares = 1000m,
        ValueUsd = valueUsd,
    };

    private void SetupCommon(
        bool stockKnown = true,
        bool holdersExist = true,
        List<StockHolder>? holders = null,
        int total = 0,
        StockPositionsSummary? summary = null)
    {
        _holdingRepo
            .Setup(r => r.GetGloballyLatestQuarterAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync((2026, 1));
        _stockRepo
            .Setup(r => r.GetTickerIdMapAsync(It.IsAny<IEnumerable<string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(stockKnown ? new Dictionary<string, Guid> { ["AAPL"] = Guid.NewGuid() } : []);
        _stockHolderRepo
            .Setup(r => r.ExistsForQuarterAsync("AAPL", 2026, 1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(holdersExist);
        _stockHolderRepo
            .Setup(r => r.GetPagedAsync("AAPL", 2026, 1, It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((holders ?? [], total));
        _summaryRepo
            .Setup(r => r.GetAsync("AAPL", 2026, 1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(summary);
        _filerRepo
            .Setup(r => r.GetTrackedByCiksAsync(It.IsAny<IReadOnlyCollection<string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
        _sender
            .Setup(s => s.Send(It.IsAny<ImportStockHoldersCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ImportStockHoldersResult(0, false, false));
    }

    [Fact]
    public async Task FirstRequest_TriggersLazyImport()
    {
        SetupCommon(holdersExist: false);

        await CreateHandler().Handle(new GetStockAllInvestorsQuery("aapl"), CancellationToken.None);

        _sender.Verify(s => s.Send(
            It.Is<ImportStockHoldersCommand>(c => c.Symbol == "AAPL" && c.Year == 2026 && c.Quarter == 1),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CachedQuarter_SkipsImport()
    {
        SetupCommon(holdersExist: true, holders: [Holder("0001", "SOME FUND", 100m)], total: 1);

        await CreateHandler().Handle(new GetStockAllInvestorsQuery("AAPL"), CancellationToken.None);

        _sender.Verify(s => s.Send(It.IsAny<ImportStockHoldersCommand>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task CheckedNoDataMarker_SkipsImportAndHidesSummary()
    {
        // Fresh marker (all-null metrics) = a recent import found nothing;
        // page views must not re-hit FMP, and the FE must see summary: null.
        SetupCommon(holdersExist: false, holders: [], total: 0,
            summary: new StockPositionsSummary
            {
                Symbol = "AAPL", Year = 2026, Quarter = 1,
                UpdatedAt = DateTime.UtcNow.AddHours(-1),
            });

        var result = await CreateHandler().Handle(new GetStockAllInvestorsQuery("AAPL"), CancellationToken.None);

        _sender.Verify(s => s.Send(It.IsAny<ImportStockHoldersCommand>(), It.IsAny<CancellationToken>()), Times.Never);
        result.Data!.Summary.Should().BeNull();
    }

    [Fact]
    public async Task ExpiredNoDataMarker_RetriesImport()
    {
        // A marker minted during an FMP outage must self-heal — retry once it's
        // older than the TTL instead of blanking the stock for the whole quarter.
        SetupCommon(holdersExist: false, holders: [], total: 0,
            summary: new StockPositionsSummary
            {
                Symbol = "AAPL", Year = 2026, Quarter = 1,
                UpdatedAt = DateTime.UtcNow.AddDays(-4),
            });

        await CreateHandler().Handle(new GetStockAllInvestorsQuery("AAPL"), CancellationToken.None);

        _sender.Verify(s => s.Send(
            It.Is<ImportStockHoldersCommand>(c => c.Symbol == "AAPL"),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task UnknownTicker_NeverTriggersImportAndReturnsNotFound()
    {
        // The lazy import is gated to known tickers — garbage symbols must not
        // burn FMP quota or write marker rows.
        SetupCommon(stockKnown: false, holdersExist: false, holders: [], total: 0);

        var result = await CreateHandler().Handle(new GetStockAllInvestorsQuery("NOPE"), CancellationToken.None);

        result.StockFound.Should().BeFalse();
        result.Data.Should().BeNull();
        _sender.Verify(s => s.Send(It.IsAny<ImportStockHoldersCommand>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task PrewarmedExoticSymbol_NotInStocksTable_ServesFromDb()
    {
        // Cached by the bulk pre-warm but absent from market.stocks — must serve
        // without attempting an import.
        SetupCommon(stockKnown: false, holdersExist: true,
            holders: [Holder("0001", "SOME FUND", 100m)], total: 1);

        var result = await CreateHandler().Handle(new GetStockAllInvestorsQuery("AAPL"), CancellationToken.None);

        result.StockFound.Should().BeTrue();
        result.Data!.Items.Should().HaveCount(1);
        _sender.Verify(s => s.Send(It.IsAny<ImportStockHoldersCommand>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task TrackedHolder_GetsLinkFieldsAndFlag()
    {
        var filer = new Filer
        {
            Id = Guid.NewGuid(),
            Cik = TrackedCik,
            Slug = "berkshire-hathaway",
            Name = "Berkshire Hathaway Inc",
            IsFeatured = true,
        };
        SetupCommon(
            holders:
            [
                Holder(TrackedCik, "BERKSHIRE HATHAWAY INC", 50_000m),
                Holder("0009999999", "RANDOM FUND LLC", 10_000m),
            ],
            total: 2);
        _filerRepo
            .Setup(r => r.GetTrackedByCiksAsync(It.IsAny<IReadOnlyCollection<string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<string, Filer> { [TrackedCik] = filer });
        _personRepo
            .Setup(r => r.GetByPrimaryFilerIdsAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Person>().ToLookup(p => p.PrimaryFilerId));

        var result = await CreateHandler().Handle(new GetStockAllInvestorsQuery("AAPL"), CancellationToken.None);

        var items = result.Data!.Items;
        items.Should().HaveCount(2);

        var curated = items.Single(i => i.Cik == TrackedCik);
        curated.Slug.Should().Be("berkshire-hathaway");
        curated.Kind.Should().Be("filer");

        var plain = items.Single(i => i.Cik == "0009999999");
        plain.Slug.Should().BeNull();
        plain.DisplayName.Should().BeNull();
    }

    [Fact]
    public async Task SummaryAndPaging_AreMapped()
    {
        SetupCommon(
            holders: [Holder("0001", "SOME FUND", 100m)],
            total: 4817,
            summary: new StockPositionsSummary
            {
                Symbol = "AAPL",
                Year = 2026,
                Quarter = 1,
                InvestorsHolding = 4817,
                OwnershipPercent = 58.7404m,
                PutCallRatio = 1.1115m,
            });

        var result = await CreateHandler().Handle(
            new GetStockAllInvestorsQuery("AAPL", Page: 2, PageSize: 50), CancellationToken.None);

        var data = result.Data!;
        data.Year.Should().Be(2026);
        data.Quarter.Should().Be(1);
        data.Page.Should().Be(2);
        data.TotalItems.Should().Be(4817);
        data.TotalPages.Should().Be(97); // ceil(4817 / 50)
        data.Summary!.InvestorsHolding.Should().Be(4817);
        data.Summary.OwnershipPercent.Should().Be(58.7404m);
        data.Summary.PutCallRatio.Should().Be(1.1115m);
    }
}
