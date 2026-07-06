using FluentAssertions;
using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Common.Models.FmpClient;
using MarketPal.Application.DataImport.Commands.ImportSp500HistoricalPrices;
using MarketPal.Domain.Market;
using Microsoft.Extensions.Logging;
using Moq;

namespace MarketPal.Application.Tests.DataImport.Commands.ImportSp500HistoricalPrices;

public class ImportSp500HistoricalPricesHandlerTests
{
    private readonly Mock<IFmpClient> _fmp = new();
    private readonly Mock<IHistoricalPriceRepository> _repo = new();

    private ImportSp500HistoricalPricesHandler CreateHandler() =>
        new(_fmp.Object, _repo.Object, new Mock<ILogger<ImportSp500HistoricalPricesHandler>>().Object);

    private void SetupFetch(params FmpHistoricalPriceData[] prices) =>
        _fmp.Setup(f => f.GetHistoricalPriceEodAsync(
                It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(prices.ToList());

    [Fact]
    public async Task Handle_NoStoredHistory_BackfillsFifteenYearsToToday()
    {
        _repo.Setup(r => r.GetLatestDateAsync(KnownStocks.Sp500TrId, PriceWindow.Daily, It.IsAny<CancellationToken>()))
             .ReturnsAsync((DateOnly?)null);
        SetupFetch(new FmpHistoricalPriceData(new DateOnly(2026, 7, 2), 16739.26m, 0));

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        await CreateHandler().Handle(new ImportSp500HistoricalPricesCommand(), CancellationToken.None);

        // Window must match ImportSp500HistoricalPricesHandler.BackfillYears (15).
        _fmp.Verify(f => f.GetHistoricalPriceEodAsync(
            KnownStocks.Sp500TrTicker,
            today.AddYears(-15).ToString("yyyy-MM-dd"),
            today.ToString("yyyy-MM-dd"),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_ExistingHistory_FetchesFromLatestStoredDate()
    {
        var latest = new DateOnly(2026, 6, 30);
        _repo.Setup(r => r.GetLatestDateAsync(KnownStocks.Sp500TrId, PriceWindow.Daily, It.IsAny<CancellationToken>()))
             .ReturnsAsync(latest);
        SetupFetch(new FmpHistoricalPriceData(new DateOnly(2026, 7, 2), 16739.26m, 0));

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        await CreateHandler().Handle(new ImportSp500HistoricalPricesCommand(), CancellationToken.None);

        _fmp.Verify(f => f.GetHistoricalPriceEodAsync(
            KnownStocks.Sp500TrTicker,
            latest.ToString("yyyy-MM-dd"),
            today.ToString("yyyy-MM-dd"),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_FetchedPrices_UpsertsRowsMappedToDailyWindowAndReturnsCounts()
    {
        _repo.Setup(r => r.GetLatestDateAsync(It.IsAny<Guid>(), It.IsAny<PriceWindow>(), It.IsAny<CancellationToken>()))
             .ReturnsAsync((DateOnly?)null);
        SetupFetch(
            new FmpHistoricalPriceData(new DateOnly(2026, 7, 2), 16739.26m, 0),
            new FmpHistoricalPriceData(new DateOnly(2026, 7, 1), 16738.56m, 0));

        IReadOnlyList<HistoricalPrice>? captured = null;
        _repo.Setup(r => r.UpsertAsync(It.IsAny<IReadOnlyList<HistoricalPrice>>(), It.IsAny<CancellationToken>()))
             .Callback<IReadOnlyList<HistoricalPrice>, CancellationToken>((rows, _) => captured = rows)
             .ReturnsAsync(2);

        var result = await CreateHandler().Handle(new ImportSp500HistoricalPricesCommand(), CancellationToken.None);

        result.Fetched.Should().Be(2);
        result.Inserted.Should().Be(2);

        captured.Should().NotBeNull();
        var rows = captured!;
        rows.Should().HaveCount(2);
        rows.Should().OnlyContain(p => p.StockId == KnownStocks.Sp500TrId && p.Window == PriceWindow.Daily);
        rows.Should().ContainSingle(p => p.Date == new DateOnly(2026, 7, 2) && p.Price == 16739.26m && p.Volume == 0);
    }

    [Fact]
    public async Task Handle_FmpReturnsNothing_DoesNotUpsertAndReturnsZero()
    {
        _repo.Setup(r => r.GetLatestDateAsync(It.IsAny<Guid>(), It.IsAny<PriceWindow>(), It.IsAny<CancellationToken>()))
             .ReturnsAsync((DateOnly?)null);
        SetupFetch();

        var result = await CreateHandler().Handle(new ImportSp500HistoricalPricesCommand(), CancellationToken.None);

        result.Fetched.Should().Be(0);
        result.Inserted.Should().Be(0);
        _repo.Verify(r => r.UpsertAsync(It.IsAny<IReadOnlyList<HistoricalPrice>>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }
}
