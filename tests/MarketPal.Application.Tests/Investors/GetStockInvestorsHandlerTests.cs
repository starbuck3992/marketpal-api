using FluentAssertions;
using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Investors.Queries.GetStockInvestors;
using MarketPal.Domain.Investors;
using Moq;

namespace MarketPal.Application.Tests.Investors;

public class GetStockInvestorsHandlerTests
{
    private readonly Mock<IStockRepository> _stockRepo = new();
    private readonly Mock<IStockQuoteRepository> _quoteRepo = new();
    private readonly Mock<IFilerHoldingRepository> _holdingRepo = new();
    private readonly Mock<IPersonRepository> _personRepo = new();

    private GetStockInvestorsHandler CreateHandler() =>
        new(_stockRepo.Object, _quoteRepo.Object, _holdingRepo.Object, _personRepo.Object);

    private static Filer CreateFiler(string slug, string name) => new()
    {
        Id = Guid.NewGuid(),
        Cik = "0001067983",
        Slug = slug,
        Name = name,
    };

    private static FilerHolding CreateHolding(Filer filer, decimal shares) => new()
    {
        FilerId = filer.Id,
        Filer = filer,
        Year = 2026,
        Quarter = 1,
        Cusip = "037833100",
        Symbol = "AAPL",
        NameOfIssuer = "APPLE INC",
        PutCallShare = "SHARE",
        Shares = shares,
        ValueUsd = shares * 200m,
        WeightPct = 5m,
    };

    private void SetupCommon(Guid stockId, List<FilerHolding> positions, decimal? sharesOutstanding)
    {
        _stockRepo
            .Setup(r => r.GetTickerIdMapAsync(It.IsAny<IEnumerable<string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<string, Guid> { ["AAPL"] = stockId });
        _holdingRepo
            .Setup(r => r.GetGloballyLatestQuarterAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync((2026, 1));
        _holdingRepo
            .Setup(r => r.GetForStockAsync(stockId, "AAPL", 2026, 1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(positions);
        _quoteRepo
            .Setup(r => r.GetSharesOutstandingAsync(stockId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(sharesOutstanding);
        _personRepo
            .Setup(r => r.GetByPrimaryFilerIdsAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Person>().ToLookup(p => p.PrimaryFilerId));
    }

    [Fact]
    public async Task WithSharesOutstanding_ComputesOwnershipAndPctHeld()
    {
        var stockId = Guid.NewGuid();
        var positions = new List<FilerHolding>
        {
            CreateHolding(CreateFiler("berkshire-hathaway", "Berkshire Hathaway Inc"), 300_000_000m),
            CreateHolding(CreateFiler("some-fund", "Some Fund LP"), 200_000_000m),
        };
        SetupCommon(stockId, positions, sharesOutstanding: 10_000_000_000m);

        var result = await CreateHandler().Handle(
            new GetStockInvestorsQuery("AAPL"), CancellationToken.None);

        result.Should().NotBeNull();
        result!.PctHeldByInstitutions.Should().Be(5m); // 500M / 10B
        result.Investors.Should().HaveCount(2);
        result.Investors[0].OwnershipPct.Should().Be(3m);
        result.Investors[1].OwnershipPct.Should().Be(2m);
    }

    [Fact]
    public async Task WithoutSharesOutstanding_PercentagesAreNull()
    {
        var stockId = Guid.NewGuid();
        var positions = new List<FilerHolding>
        {
            CreateHolding(CreateFiler("berkshire-hathaway", "Berkshire Hathaway Inc"), 300_000_000m),
        };
        SetupCommon(stockId, positions, sharesOutstanding: null);

        var result = await CreateHandler().Handle(
            new GetStockInvestorsQuery("AAPL"), CancellationToken.None);

        result.Should().NotBeNull();
        result!.PctHeldByInstitutions.Should().BeNull();
        result.Investors.Single().OwnershipPct.Should().BeNull();
    }
}
