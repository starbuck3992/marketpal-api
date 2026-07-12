using FluentAssertions;
using MarketPal.Application.Alerts.Queries.GetAlertMetricCatalog;

namespace MarketPal.Application.Tests.Alerts.Queries;

public class GetAlertMetricCatalogHandlerTests
{
    [Fact]
    public async Task Handle_ReturnsGroupedCatalog()
    {
        var result = await new GetAlertMetricCatalogHandler()
            .Handle(new GetAlertMetricCatalogQuery(), CancellationToken.None);

        result.Should().HaveCount(5);
        result.Select(g => g.Source).Should().Contain("IncomeStatement");
        result.Single(g => g.Source == "IncomeStatement").Metrics.Should().Contain("Revenue");
    }
}
