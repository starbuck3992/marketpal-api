using FluentAssertions;
using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Investors.Queries.GetStockInvestorsHistory;
using Moq;

namespace MarketPal.Application.Tests.Investors;

public class GetStockInvestorsHistoryHandlerTests
{
    private readonly Mock<IStockRepository> _stockRepo = new();
    private readonly Mock<IStockQuoteRepository> _quoteRepo = new();
    private readonly Mock<IFilerHoldingRepository> _holdingRepo = new();

    private GetStockInvestorsHistoryHandler CreateHandler() =>
        new(_stockRepo.Object, _quoteRepo.Object, _holdingRepo.Object);

    private void SetupStock(string ticker, Guid? stockId, decimal? sharesOutstanding = null)
    {
        var map = stockId.HasValue
            ? new Dictionary<string, Guid> { [ticker] = stockId.Value }
            : [];
        _stockRepo
            .Setup(r => r.GetTickerIdMapAsync(It.IsAny<IEnumerable<string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(map);

        if (stockId.HasValue)
        {
            _quoteRepo
                .Setup(r => r.GetSharesOutstandingAsync(stockId.Value, It.IsAny<CancellationToken>()))
                .ReturnsAsync(sharesOutstanding);
        }
    }

    private void SetupHistory(
        Guid? stockId, string ticker,
        List<(int Year, int Quarter, int HoldersCount, decimal TotalShares, decimal TotalValueUsd)> rows)
    {
        _holdingRepo
            .Setup(r => r.GetOwnershipHistoryAsync(stockId, ticker, It.IsAny<CancellationToken>()))
            .ReturnsAsync(rows);
    }

    [Fact]
    public async Task UnknownTicker_NoStockAndNoHoldings_ReturnsNull()
    {
        SetupStock("NOPE", null);
        SetupHistory(null, "NOPE", []);

        var result = await CreateHandler().Handle(
            new GetStockInvestorsHistoryQuery("nope"), CancellationToken.None);

        result.Should().BeNull();
    }

    [Fact]
    public async Task KnownStockNeverHeld_ReturnsEmptyPoints()
    {
        var stockId = Guid.NewGuid();
        SetupStock("AAPL", stockId);
        SetupHistory(stockId, "AAPL", []);

        var result = await CreateHandler().Handle(
            new GetStockInvestorsHistoryQuery("AAPL"), CancellationToken.None);

        result.Should().NotBeNull();
        result!.Ticker.Should().Be("AAPL");
        result.Points.Should().BeEmpty();
    }

    [Fact]
    public async Task UnlinkedSymbolWithHoldings_Returns200Payload()
    {
        SetupStock("EXOT", null);
        SetupHistory(null, "EXOT", [(2025, 4, 3, 1000m, 50000m)]);

        var result = await CreateHandler().Handle(
            new GetStockInvestorsHistoryQuery("exot"), CancellationToken.None);

        result.Should().NotBeNull();
        result!.Points.Should().HaveCount(1);
        result.Points[0].HoldersCount.Should().Be(3);
    }

    [Fact]
    public async Task MapsRowsChronologicallyWithLabels()
    {
        var stockId = Guid.NewGuid();
        SetupStock("AAPL", stockId);
        SetupHistory(stockId, "AAPL",
        [
            (2024, 3, 12, 915_000_000m, 210_000_000_000m),
            (2024, 4, 14, 920_000_000m, 230_000_000_000m),
        ]);

        var result = await CreateHandler().Handle(
            new GetStockInvestorsHistoryQuery(" aapl "), CancellationToken.None);

        result.Should().NotBeNull();
        result!.Ticker.Should().Be("AAPL");
        result.Points.Should().HaveCount(2);

        var first = result.Points[0];
        first.Year.Should().Be(2024);
        first.Quarter.Should().Be(3);
        first.Label.Should().Be("Q3 2024");
        first.HoldersCount.Should().Be(12);
        first.TotalShares.Should().Be(915_000_000m);
        first.TotalValueUsd.Should().Be(210_000_000_000m);
        first.PctHeldByInstitutions.Should().BeNull();

        result.Points[1].Label.Should().Be("Q4 2024");
    }

    [Fact]
    public async Task WithSharesOutstanding_ComputesPctHeldPerPoint()
    {
        var stockId = Guid.NewGuid();
        SetupStock("AAPL", stockId, sharesOutstanding: 15_000_000_000m);
        SetupHistory(stockId, "AAPL",
        [
            (2024, 3, 12, 915_000_000m, 210_000_000_000m),
            (2024, 4, 14, 1_500_000_000m, 230_000_000_000m),
        ]);

        var result = await CreateHandler().Handle(
            new GetStockInvestorsHistoryQuery("AAPL"), CancellationToken.None);

        result!.Points[0].PctHeldByInstitutions.Should().Be(6.1m);
        result.Points[1].PctHeldByInstitutions.Should().Be(10m);
    }

    [Fact]
    public async Task EmptyTicker_ReturnsNullWithoutQuerying()
    {
        var result = await CreateHandler().Handle(
            new GetStockInvestorsHistoryQuery("   "), CancellationToken.None);

        result.Should().BeNull();
        _holdingRepo.Verify(
            r => r.GetOwnershipHistoryAsync(It.IsAny<Guid?>(), It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }
}
