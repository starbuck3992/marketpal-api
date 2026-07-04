using FluentAssertions;
using MarketPal.Application.Alerts.Queries.GetAlerts;
using MarketPal.Application.Common.Interfaces;
using MarketPal.Domain.Alerts;
using Moq;

namespace MarketPal.Application.Tests.Alerts.Queries;

public class GetAlertsHandlerTests
{
    private readonly Mock<IAlertRepository> _alerts = new();
    private readonly Guid _userId = Guid.NewGuid();

    [Fact]
    public async Task Handle_MapsAllAlertsToDtos()
    {
        var metric = AlertTestFactory.MetricAlert(_userId, AlertTestFactory.StockWith("AAPL"));
        var report = AlertTestFactory.ReportAlert(_userId, AlertTestFactory.StockWith("MSFT"));
        _alerts.Setup(a => a.GetByUserIdAsync(_userId, It.IsAny<CancellationToken>()))
               .ReturnsAsync([metric, report]);

        var result = await new GetAlertsHandler(_alerts.Object).Handle(new GetAlertsQuery(_userId), CancellationToken.None);

        result.Should().HaveCount(2);
        result.Select(a => a.Type).Should().BeEquivalentTo("MetricThreshold", "ReportEvent");
        result.Select(a => a.Ticker).Should().BeEquivalentTo("AAPL", "MSFT");
    }

    [Fact]
    public async Task Handle_NoAlerts_ReturnsEmptyList()
    {
        _alerts.Setup(a => a.GetByUserIdAsync(_userId, It.IsAny<CancellationToken>())).ReturnsAsync([]);

        var result = await new GetAlertsHandler(_alerts.Object).Handle(new GetAlertsQuery(_userId), CancellationToken.None);

        result.Should().BeEmpty();
    }
}
