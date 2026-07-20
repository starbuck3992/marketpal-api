using FluentAssertions;
using MarketPal.Application.Alerts.Queries.GetAlertFires;
using MarketPal.Application.Common.Interfaces;
using MarketPal.Domain.Alerts;
using Moq;

namespace MarketPal.Application.Tests.Alerts.Queries;

public class GetAlertFiresHandlerTests
{
    private readonly Mock<IAlertFireRepository> _fires = new();
    private readonly Guid _userId = Guid.NewGuid();

    [Fact]
    public async Task Handle_MapsFiresToDtosWithAlertContext()
    {
        var alert = AlertTestFactory.MetricAlert(_userId, AlertTestFactory.StockWith("AAPL"), "AAPL revenue");
        var fire = new AlertFire
        {
            Id = Guid.NewGuid(),
            AlertId = alert.Id,
            Alert = alert,
            UserId = _userId,
            EventKey = "metric:x:2025:FY",
            DeliveryChannelsSnapshot = "Email",
            Status = AlertFireStatus.Sent,
            ObservedValue = 2_000_000_000m,
            ThresholdValueAtFire = 1_000_000_000m,
            FiredForPeriod = "FY-2025",
            TriggeredAt = new DateTime(2026, 7, 1, 0, 0, 0, DateTimeKind.Utc)
        };
        _fires.Setup(f => f.GetByUserIdPagedAsync(_userId, 0, 20, It.IsAny<CancellationToken>()))
              .ReturnsAsync(([fire], 1));

        var result = await new GetAlertFiresHandler(_fires.Object)
            .Handle(new GetAlertFiresQuery(_userId, 0, 20), CancellationToken.None);

        result.TotalCount.Should().Be(1);
        var dto = result.Items.Single();
        dto.AlertName.Should().Be("AAPL revenue");
        dto.Ticker.Should().Be("AAPL");
        dto.Type.Should().Be("MetricThreshold");
        dto.MetricName.Should().Be("Revenue");
        dto.EventType.Should().BeNull();
        dto.Status.Should().Be("Sent");
        dto.FiredForPeriod.Should().Be("FY-2025");
        dto.LastError.Should().BeNull();
    }

    [Fact]
    public async Task Handle_FailedFire_ExposesLastError()
    {
        var alert = AlertTestFactory.MetricAlert(_userId, AlertTestFactory.StockWith("AAPL"), "AAPL revenue");
        var fire = new AlertFire
        {
            Id = Guid.NewGuid(),
            AlertId = alert.Id,
            Alert = alert,
            UserId = _userId,
            EventKey = "metric:x:2025:FY",
            DeliveryChannelsSnapshot = "Discord",
            Status = AlertFireStatus.Failed,
            LastError = "Discord not connected",
            TriggeredAt = new DateTime(2026, 7, 1, 0, 0, 0, DateTimeKind.Utc)
        };
        _fires.Setup(f => f.GetByUserIdPagedAsync(_userId, 0, 20, It.IsAny<CancellationToken>()))
              .ReturnsAsync(([fire], 1));

        var result = await new GetAlertFiresHandler(_fires.Object)
            .Handle(new GetAlertFiresQuery(_userId, 0, 20), CancellationToken.None);

        var dto = result.Items.Single();
        dto.Status.Should().Be("Failed");
        dto.LastError.Should().Be("Discord not connected");
    }

    [Fact]
    public async Task Handle_NoFires_ReturnsEmpty()
    {
        _fires.Setup(f => f.GetByUserIdPagedAsync(_userId, 0, 20, It.IsAny<CancellationToken>()))
              .ReturnsAsync(([], 0));

        var result = await new GetAlertFiresHandler(_fires.Object)
            .Handle(new GetAlertFiresQuery(_userId, 0, 20), CancellationToken.None);

        result.TotalCount.Should().Be(0);
        result.Items.Should().BeEmpty();
    }
}
