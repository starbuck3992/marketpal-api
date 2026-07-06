using FluentAssertions;
using MarketPal.Application.Alerts.Commands.ReimportAlertMetrics;
using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Common.Models;
using MarketPal.Application.Financials.Queries.GetKeyMetrics;
using MarketPal.Application.Financials.Queries.GetRatios;
using MediatR;
using Microsoft.Extensions.Logging;
using Moq;

namespace MarketPal.Application.Tests.Alerts.Commands;

public class ReimportAlertMetricsHandlerTests
{
    private readonly Mock<IAlertRepository> _alerts = new();
    private readonly Mock<IStockRepository> _stocks = new();
    private readonly Mock<IKeyMetricsRepository> _keyMetrics = new();
    private readonly Mock<ISender> _sender = new();

    private ReimportAlertMetricsHandler CreateHandler() =>
        new(_alerts.Object, _stocks.Object, _keyMetrics.Object, _sender.Object,
            Mock.Of<ILogger<ReimportAlertMetricsHandler>>());

    private void SetupAlertedStocks(params (Guid Id, string Ticker)[] stocks)
    {
        _alerts.Setup(a => a.GetStockIdsWithEnabledMetricInAsync(It.IsAny<IReadOnlyCollection<string>>(), It.IsAny<CancellationToken>()))
               .ReturnsAsync(stocks.Select(s => s.Id).ToList());
        _stocks.Setup(s => s.GetSummariesByIdsAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
               .ReturnsAsync(stocks.ToDictionary(s => s.Id, s => new StockSummary(s.Id, s.Ticker, s.Ticker + " Inc.", null, null, null, null)));
    }

    [Fact]
    public async Task Handle_NoAlertedStocks_ReturnsZeroAndImportsNothing()
    {
        _alerts.Setup(a => a.GetStockIdsWithEnabledMetricInAsync(It.IsAny<IReadOnlyCollection<string>>(), It.IsAny<CancellationToken>()))
               .ReturnsAsync(new List<Guid>());

        var result = await CreateHandler().Handle(new ReimportAlertMetricsCommand(), CancellationToken.None);

        result.StocksRefreshed.Should().Be(0);
        _sender.Verify(s => s.Send(It.IsAny<GetKeyMetricsQuery>(), It.IsAny<CancellationToken>()), Times.Never);
        _sender.Verify(s => s.Send(It.IsAny<GetRatiosQuery>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_AlertedStock_ImportsBothFrequenciesForKmAndRatios()
    {
        SetupAlertedStocks((Guid.NewGuid(), "AAPL"));
        _sender.Setup(s => s.Send(It.IsAny<GetKeyMetricsQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(new GetKeyMetricsResult(true, []));
        _sender.Setup(s => s.Send(It.IsAny<GetRatiosQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(new GetRatiosResult(true, []));

        var result = await CreateHandler().Handle(new ReimportAlertMetricsCommand(), CancellationToken.None);

        result.StocksRefreshed.Should().Be(1);
        _sender.Verify(s => s.Send(It.IsAny<GetKeyMetricsQuery>(), It.IsAny<CancellationToken>()), Times.Exactly(2)); // FY + quarter
        _sender.Verify(s => s.Send(It.IsAny<GetRatiosQuery>(), It.IsAny<CancellationToken>()), Times.Exactly(2));
        _keyMetrics.Verify(r => r.ClearChangeTracker(), Times.Once);
    }

    [Fact]
    public async Task Handle_AllTickersFail_ThrowsSoTheJobExitsNonZero()
    {
        SetupAlertedStocks((Guid.NewGuid(), "AAPL"));
        _sender.Setup(s => s.Send(It.IsAny<GetKeyMetricsQuery>(), It.IsAny<CancellationToken>()))
               .ThrowsAsync(new InvalidOperationException("FMP down"));

        // A total failure must surface (exit code 1 → Cloud Monitoring pages), not report success.
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            CreateHandler().Handle(new ReimportAlertMetricsCommand(), CancellationToken.None));

        _keyMetrics.Verify(r => r.ClearChangeTracker(), Times.Once); // finally still ran
    }

    [Fact]
    public async Task Handle_PartialFailure_RefreshesGoodTickersAndDoesNotThrow()
    {
        SetupAlertedStocks((Guid.NewGuid(), "AAA"), (Guid.NewGuid(), "BBB"));
        _sender.Setup(s => s.Send(It.Is<GetKeyMetricsQuery>(q => q.Ticker == "AAA"), It.IsAny<CancellationToken>())).ReturnsAsync(new GetKeyMetricsResult(true, []));
        _sender.Setup(s => s.Send(It.Is<GetRatiosQuery>(q => q.Ticker == "AAA"), It.IsAny<CancellationToken>())).ReturnsAsync(new GetRatiosResult(true, []));
        _sender.Setup(s => s.Send(It.Is<GetKeyMetricsQuery>(q => q.Ticker == "BBB"), It.IsAny<CancellationToken>())).ThrowsAsync(new InvalidOperationException("one bad ticker"));

        var result = await CreateHandler().Handle(new ReimportAlertMetricsCommand(), CancellationToken.None);

        result.StocksRefreshed.Should().Be(1); // AAA refreshed; BBB skipped, no throw (partial failure)
    }
}
