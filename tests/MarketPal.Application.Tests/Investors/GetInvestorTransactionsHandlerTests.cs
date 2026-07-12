using FluentAssertions;
using Gridify;
using Gridify.Syntax;
using MarketPal.Application.Common;
using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Investors.Mappers;
using MarketPal.Application.Investors.Queries.GetInvestorTransactions;
using MarketPal.Domain.Investors;
using MarketPal.Domain.Market;
using Moq;

namespace MarketPal.Application.Tests.Investors;

public class GetInvestorTransactionsHandlerTests
{
    private readonly Mock<IPersonRepository> _personRepo = new();
    private readonly Mock<IFilerRepository> _filerRepo = new();
    private readonly Mock<IFilerHoldingRepository> _holdingRepo = new();

    private GetInvestorTransactionsHandler CreateHandler() =>
        new(
            new InvestorSlugResolver(_personRepo.Object, _filerRepo.Object),
            _holdingRepo.Object,
            new FilerHoldingGridifyMapper());

    private static Filer CreateFiler() => new()
    {
        Id = Guid.NewGuid(),
        Cik = "0001067983",
        Slug = "berkshire-hathaway",
        Name = "Berkshire Hathaway Inc",
    };

    private void SetupResolvableFiler(Filer filer)
    {
        _personRepo
            .Setup(r => r.GetBySlugWithPrimaryFilerAsync(filer.Slug, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Person?)null);
        _filerRepo
            .Setup(r => r.GetBySlugWithPerformanceAsync(filer.Slug, It.IsAny<CancellationToken>()))
            .ReturnsAsync(filer);
        _personRepo
            .Setup(r => r.GetByPrimaryFilerIdAsync(filer.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
    }

    private static FilerHolding CreateHolding(Guid filerId) => new()
    {
        FilerId = filerId,
        Year = 2026,
        Quarter = 1,
        Cusip = "037833100",
        Symbol = "AAPL",
        NameOfIssuer = "APPLE INC",
        PutCallShare = "SHARE",
        Shares = 84_375_856m,
        ValueUsd = 17_457_365_000m,
        WeightPct = 6.64m,
        ChangeInWeightPct = -3.6m,
        SharesDelta = -45_780_506m,
        Action = "reduce",
    };

    [Fact]
    public async Task UnknownSlug_ReturnsInvestorNotFound()
    {
        _personRepo
            .Setup(r => r.GetBySlugWithPrimaryFilerAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Person?)null);
        _filerRepo
            .Setup(r => r.GetBySlugWithPerformanceAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Filer?)null);

        var result = await CreateHandler().Handle(
            new GetInvestorTransactionsQuery("nobody", new GridifyQuery()), CancellationToken.None);

        result.InvestorFound.Should().BeFalse();
        result.List.Should().BeNull();
        _holdingRepo.Verify(
            r => r.GetTransactionsAsync(It.IsAny<Guid>(), It.IsAny<GridifyQuery>(),
                It.IsAny<IGridifyMapper<FilerHolding>>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task GridifyFilteringError_ReturnsInvalidGridQueryWithMessage()
    {
        var filer = CreateFiler();
        SetupResolvableFiler(filer);
        _holdingRepo
            .Setup(r => r.GetTransactionsAsync(filer.Id, It.IsAny<GridifyQuery>(),
                It.IsAny<IGridifyMapper<FilerHolding>>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new GridifyFilteringException("bad filter syntax"));

        var result = await CreateHandler().Handle(
            new GetInvestorTransactionsQuery(filer.Slug, new GridifyQuery { Filter = "nope==1" }),
            CancellationToken.None);

        result.InvestorFound.Should().BeTrue();
        result.ValidGridQuery.Should().BeFalse();
        result.GridError.Should().Be("bad filter syntax");
        result.List.Should().BeNull();
    }

    [Fact]
    public async Task GridifyMapperError_ReturnsInvalidGridQueryWithMessage()
    {
        var filer = CreateFiler();
        SetupResolvableFiler(filer);
        _holdingRepo
            .Setup(r => r.GetTransactionsAsync(filer.Id, It.IsAny<GridifyQuery>(),
                It.IsAny<IGridifyMapper<FilerHolding>>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new GridifyMapperException("unknown field 'foo'"));

        var result = await CreateHandler().Handle(
            new GetInvestorTransactionsQuery(filer.Slug, new GridifyQuery { OrderBy = "foo" }),
            CancellationToken.None);

        result.InvestorFound.Should().BeTrue();
        result.ValidGridQuery.Should().BeFalse();
        result.GridError.Should().Be("unknown field 'foo'");
    }

    [Fact]
    public async Task HappyPath_MapsRowsAndComputesPaging()
    {
        var filer = CreateFiler();
        SetupResolvableFiler(filer);

        var holding = CreateHolding(filer.Id);
        holding.StockId = Guid.NewGuid();
        holding.Stock = new Stock
        {
            Id = holding.StockId.Value,
            Ticker = "AAPL",
            Name = "Apple Inc",
            Exchange = "NASDAQ",
            ExchangeFullName = "NASDAQ Global Select",
            Currency = "USD",
            Sector = "Technology",
            Industry = "Consumer Electronics",
            Country = "US",
            LogoUrl = "https://img.example/AAPL.png",
        };

        _holdingRepo
            .Setup(r => r.GetTransactionsAsync(filer.Id, It.IsAny<GridifyQuery>(),
                It.IsAny<IGridifyMapper<FilerHolding>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(([holding], 214));

        var result = await CreateHandler().Handle(
            new GetInvestorTransactionsQuery(filer.Slug, new GridifyQuery { Page = 1, PageSize = 50 }),
            CancellationToken.None);

        result.InvestorFound.Should().BeTrue();
        result.ValidGridQuery.Should().BeTrue();
        result.List.Should().NotBeNull();
        result.List!.TotalItems.Should().Be(214);
        result.List.TotalPages.Should().Be(5);
        result.List.Page.Should().Be(1);
        result.List.PageSize.Should().Be(50);

        var dto = result.List.Items.Should().ContainSingle().Subject;
        dto.StockId.Should().Be(holding.StockId);
        dto.Ticker.Should().Be("AAPL");
        dto.Symbol.Should().Be("AAPL");
        dto.NameOfIssuer.Should().Be("APPLE INC");
        dto.LogoUrl.Should().Be("https://img.example/AAPL.png");
        dto.Year.Should().Be(2026);
        dto.Quarter.Should().Be(1);
        dto.Label.Should().Be("Q1 2026");
        dto.Action.Should().Be("reduce");
        dto.SharesDelta.Should().Be(-45_780_506m);
        dto.Shares.Should().Be(84_375_856m);
        dto.WeightPct.Should().Be(6.64m);
        dto.ChangeInWeightPct.Should().Be(-3.6m);
        dto.ValueUsd.Should().Be(17_457_365_000m);
        dto.PutCallShare.Should().Be("SHARE");
    }

    [Fact]
    public async Task UnlinkedSecurity_TickerFallsBackToSymbol()
    {
        var filer = CreateFiler();
        SetupResolvableFiler(filer);

        var holding = CreateHolding(filer.Id);
        holding.Stock = null;
        holding.StockId = null;

        _holdingRepo
            .Setup(r => r.GetTransactionsAsync(filer.Id, It.IsAny<GridifyQuery>(),
                It.IsAny<IGridifyMapper<FilerHolding>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(([holding], 1));

        var result = await CreateHandler().Handle(
            new GetInvestorTransactionsQuery(filer.Slug, new GridifyQuery()), CancellationToken.None);

        var dto = result.List!.Items.Single();
        dto.StockId.Should().BeNull();
        dto.Ticker.Should().Be("AAPL");
        dto.LogoUrl.Should().BeNull();
    }

    [Theory]
    [InlineData(0, 0, 1, 50)]    // defaults applied
    [InlineData(-3, 0, 1, 50)]   // negative page clamped up
    [InlineData(2, 500, 2, 100)] // oversized pageSize clamped down
    [InlineData(3, 25, 3, 25)]   // valid values untouched
    public async Task PageAndPageSize_AreNormalizedBeforeQuerying(
        int page, int pageSize, int expectedPage, int expectedPageSize)
    {
        var filer = CreateFiler();
        SetupResolvableFiler(filer);

        GridifyQuery? seen = null;
        _holdingRepo
            .Setup(r => r.GetTransactionsAsync(filer.Id, It.IsAny<GridifyQuery>(),
                It.IsAny<IGridifyMapper<FilerHolding>>(), It.IsAny<CancellationToken>()))
            .Callback<Guid, GridifyQuery, IGridifyMapper<FilerHolding>, CancellationToken>(
                (_, q, _, _) => seen = q)
            .ReturnsAsync(([], 0));

        var result = await CreateHandler().Handle(
            new GetInvestorTransactionsQuery(filer.Slug, new GridifyQuery { Page = page, PageSize = pageSize }),
            CancellationToken.None);

        seen.Should().NotBeNull();
        seen!.Page.Should().Be(expectedPage);
        seen.PageSize.Should().Be(expectedPageSize);
        result.List!.TotalItems.Should().Be(0);
        result.List.TotalPages.Should().Be(0);
    }

    [Fact]
    public async Task PersonSlug_ResolvesThroughPrimaryFiler()
    {
        var filer = CreateFiler();
        var person = new Person
        {
            Id = Guid.NewGuid(),
            Slug = "warren-buffett",
            Name = "Warren Buffett",
            PrimaryFilerId = filer.Id,
            PrimaryFiler = filer,
        };

        _personRepo
            .Setup(r => r.GetBySlugWithPrimaryFilerAsync("warren-buffett", It.IsAny<CancellationToken>()))
            .ReturnsAsync(person);
        _personRepo
            .Setup(r => r.GetByPrimaryFilerIdAsync(filer.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync([person]);
        _holdingRepo
            .Setup(r => r.GetTransactionsAsync(filer.Id, It.IsAny<GridifyQuery>(),
                It.IsAny<IGridifyMapper<FilerHolding>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(([], 0));

        var result = await CreateHandler().Handle(
            new GetInvestorTransactionsQuery("warren-buffett", new GridifyQuery()), CancellationToken.None);

        result.InvestorFound.Should().BeTrue();
        _holdingRepo.Verify(
            r => r.GetTransactionsAsync(filer.Id, It.IsAny<GridifyQuery>(),
                It.IsAny<IGridifyMapper<FilerHolding>>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }
}
