using FluentAssertions;
using MarketPal.Application.Alerts;

namespace MarketPal.Application.Tests.Alerts;

public class AlertMapperTests
{
    [Fact]
    public void ToDto_MetricAlert_MapsAllFieldsAndSplitsChannels()
    {
        var userId = Guid.NewGuid();
        var stock = AlertTestFactory.StockWith("AAPL");
        var alert = AlertTestFactory.MetricAlert(userId, stock, "AAPL revenue");

        var dto = AlertMapper.ToDto(alert);

        dto.Id.Should().Be(alert.Id);
        dto.Type.Should().Be("MetricThreshold");
        dto.Ticker.Should().Be("AAPL");
        dto.Name.Should().Be("AAPL revenue");
        dto.DeliveryChannels.Should().BeEquivalentTo("Email", "Discord");
        dto.MetricName.Should().Be("Revenue");
        dto.Operator.Should().Be("GreaterThan");
        dto.ThresholdValue.Should().Be(1_000_000_000m);
        dto.Frequency.Should().Be("Annual");
        dto.EventType.Should().BeNull();
        dto.GenerateAiSummary.Should().BeNull(); // not applicable to metric alerts
    }

    [Fact]
    public void ToDto_ReportAlert_LeavesMetricFieldsNull()
    {
        var userId = Guid.NewGuid();
        var stock = AlertTestFactory.StockWith("MSFT");
        var alert = AlertTestFactory.ReportAlert(userId, stock);

        var dto = AlertMapper.ToDto(alert);

        dto.Type.Should().Be("ReportEvent");
        dto.Ticker.Should().Be("MSFT");
        dto.EventType.Should().Be("Earnings");
        dto.MetricName.Should().BeNull();
        dto.Operator.Should().BeNull();
        dto.ThresholdValue.Should().BeNull();
        dto.Frequency.Should().BeNull();
        dto.DeliveryChannels.Should().ContainSingle().Which.Should().Be("Email");
        dto.GenerateAiSummary.Should().Be(true); // report alerts surface the toggle (default on)
    }
}
