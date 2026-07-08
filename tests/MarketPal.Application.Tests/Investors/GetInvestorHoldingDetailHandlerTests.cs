using FluentAssertions;
using MarketPal.Application.Common;
using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Investors.Queries.GetInvestorHoldingDetail;
using MarketPal.Domain.Investors;
using MarketPal.Domain.Market;
using Moq;

namespace MarketPal.Application.Tests.Investors;

public class GetInvestorHoldingDetailHandlerTests
{
    private readonly Mock<IPersonRepository> _personRepo = new();
    private readonly Mock<IFilerRepository> _filerRepo = new();
    private readonly Mock<IFilerHoldingRepository> _holdingRepo = new();

    private readonly Filer _filer = new()
    {
        Id = Guid.NewGuid(), Cik = "0001138995", Slug = "larry-robbins", Name = "GLENVIEW CAPITAL MANAGEMENT",
    };

    private GetInvestorHoldingDetailHandler CreateHandler()
    {
        _personRepo.Setup(r => r.GetBySlugWithPrimaryFilerAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Person?)null);
        _filerRepo.Setup(r => r.GetBySlugWithPerformanceAsync(_filer.Slug, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_filer);
        _personRepo.Setup(r => r.GetByPrimaryFilerIdAsync(_filer.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
        return new GetInvestorHoldingDetailHandler(
            new InvestorSlugResolver(_personRepo.Object, _filerRepo.Object), _holdingRepo.Object);
    }

    private FilerHolding Holding(Stock? stock) => new()
    {
        FilerId = _filer.Id, Year = 2026, Quarter = 1,
        Cusip = "98980L101", Symbol = "ZI", StockId = stock?.Id, Stock = stock,
        NameOfIssuer = "ZOOMINFO TECHNOLOGIES INC", PutCallShare = "SHARE",
        Shares = 5_000_000m, ValueUsd = 95_100_000m, WeightPct = 2.4m, AvgPricePaid = 15m,
    };

    [Fact]
    public async Task LinkedHolding_ReturnsFullDetailWithStock()
    {
        // Import linked ZI's holding to the GTM stock via CUSIP, so Stock is populated.
        var stock = new Stock
        {
            Id = Guid.NewGuid(), Ticker = "GTM", Name = "ZoomInfo Technologies Inc",
            Exchange = "NASDAQ", ExchangeFullName = "NASDAQ", Currency = "USD",
            Sector = "Technology", Industry = "Software", Country = "US",
            Cusip = "98980L101", Quote = new StockQuote { Price = 20m },
        };
        _holdingRepo.Setup(r => r.GetByFilerAndCusipAsync(_filer.Id, "98980L101", It.IsAny<CancellationToken>()))
            .ReturnsAsync([Holding(stock)]);

        var result = await CreateHandler().Handle(
            new GetInvestorHoldingDetailQuery("larry-robbins", "98980L101"), CancellationToken.None);

        result.Should().NotBeNull();
        result!.Stock.Should().NotBeNull();
        result.Stock!.Ticker.Should().Be("GTM");
        result.Stock.Price.Should().Be(20m);
        result.Transactions.Should().HaveCount(1);
        result.UnrealizedGainUsd.Should().Be((20m - 15m) * 5_000_000m);
    }

    [Fact]
    public async Task UnlinkedHolding_OpensWithNullStock()
    {
        // Security not in our stocks table (foreign/delisted) → Stock null, but the
        // accordion still renders holding + transactions instead of erroring.
        _holdingRepo.Setup(r => r.GetByFilerAndCusipAsync(_filer.Id, "98980L101", It.IsAny<CancellationToken>()))
            .ReturnsAsync([Holding(null)]);

        var result = await CreateHandler().Handle(
            new GetInvestorHoldingDetailQuery("larry-robbins", "98980L101"), CancellationToken.None);

        result.Should().NotBeNull();
        result!.Stock.Should().BeNull();
        result.UnrealizedGainUsd.Should().BeNull(); // no price without a stock
        result.Transactions.Should().HaveCount(1);
    }

    [Fact]
    public async Task NoHoldings_ReturnsNull()
    {
        _holdingRepo.Setup(r => r.GetByFilerAndCusipAsync(_filer.Id, "037833100", It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        var result = await CreateHandler().Handle(
            new GetInvestorHoldingDetailQuery("larry-robbins", "037833100"), CancellationToken.None);

        result.Should().BeNull();
    }
}
