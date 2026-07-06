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
        var id = Guid.NewGuid();
        _alerts.Setup(a => a.GetStockIdsWithEnabledMetricInAsync(It.IsAny<IReadOnlyCollection<string>>(), It.IsAny<CancellationToken>()))
               .ReturnsAsync(new List<Guid> { id });
        _stocks.Setup(s => s.GetSummariesByIdsAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
               .ReturnsAsync(new Dictionary<Guid, StockSummary> { [id] = new(id, "AAPL", "Apple", null, null, null, null) });
        _sender.Setup(s => s.Send(It.IsAny<GetKeyMetricsQuery>(), It.IsAny<CancellationToken>()))
               .ReturnsAsync(new GetKeyMetricsResult(true, []));
        _sender.Setup(s => s.Send(It.IsAny<GetRatiosQuery>(), It.IsAny<CancellationToken>()))
               .ReturnsAsync(new GetRatiosResult(true, []));

        var result = await CreateHandler().Handle(new ReimportAlertMetricsCommand(), CancellationToken.None);

        result.StocksRefreshed.Should().Be(1);
        _sender.Verify(s => s.Send(It.IsAny<GetKeyMetricsQuery>(), It.IsAny<CancellationToken>()), Times.Exactly(2)); // FY + quarter
        _sender.Verify(s => s.Send(It.IsAny<GetRatiosQuery>(), It.IsAny<CancellationToken>()), Times.Exactly(2));
        _keyMetrics.Verify(r => r.ClearChangeTracker(), Times.Once);
    }

    [Fact]
    public async Task Handle_TickerImportThrows_IsLoggedAndSkipped_TrackerStillCleared()
    {
        var id = Guid.NewGuid();
        _alerts.Setup(a => a.GetStockIdsWithEnabledMetricInAsync(It.IsAny<IReadOnlyCollection<string>>(), It.IsAny<CancellationToken>()))
               .ReturnsAsync(new List<Guid> { id });
        _stocks.Setup(s => s.GetSummariesByIdsAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
               .ReturnsAsync(new Dictionary<Guid, StockSummary> { [id] = new(id, "AAPL", "Apple", null, null, null, null) });
        _sender.Setup(s => s.Send(It.IsAny<GetKeyMetricsQuery>(), It.IsAny<CancellationToken>()))
               .ThrowsAsync(new InvalidOperationException("FMP down"));

        var result = await CreateHandler().Handle(new ReimportAlertMetricsCommand(), CancellationToken.None);

        result.StocksRefreshed.Should().Be(0);                 // failed ticker not counted
        _keyMetrics.Verify(r => r.ClearChangeTracker(), Times.Once); // finally block still ran
    }
}
