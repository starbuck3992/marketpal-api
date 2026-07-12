using FluentAssertions;
using MarketPal.Application.Alerts.Queries.GetAlert;
using MarketPal.Application.Common.Interfaces;
using MarketPal.Domain.Alerts;
using Moq;

namespace MarketPal.Application.Tests.Alerts.Queries;

public class GetAlertHandlerTests
{
    private readonly Mock<IAlertRepository> _alerts = new();
    private readonly Guid _userId = Guid.NewGuid();

    [Fact]
    public async Task Handle_NotFoundOrNotOwner_ReturnsNull()
    {
        _alerts.Setup(a => a.GetByIdForUserAsync(It.IsAny<Guid>(), _userId, It.IsAny<bool>(), It.IsAny<CancellationToken>()))
               .ReturnsAsync((Alert?)null);

        var result = await new GetAlertHandler(_alerts.Object)
            .Handle(new GetAlertQuery(_userId, Guid.NewGuid()), CancellationToken.None);

        result.Should().BeNull();
    }

    [Fact]
    public async Task Handle_Found_ReturnsMappedDto()
    {
        var alert = AlertTestFactory.MetricAlert(_userId, AlertTestFactory.StockWith("AAPL"), "AAPL revenue");
        _alerts.Setup(a => a.GetByIdForUserAsync(alert.Id, _userId, It.IsAny<bool>(), It.IsAny<CancellationToken>())).ReturnsAsync(alert);

        var result = await new GetAlertHandler(_alerts.Object)
            .Handle(new GetAlertQuery(_userId, alert.Id), CancellationToken.None);

        result.Should().NotBeNull();
        result!.Id.Should().Be(alert.Id);
        result.Ticker.Should().Be("AAPL");
        result.Name.Should().Be("AAPL revenue");
    }
}
