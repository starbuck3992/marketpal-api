using FluentAssertions;
using MarketPal.Application.Alerts;
using MarketPal.Domain.Financials;

namespace MarketPal.Application.Tests.Alerts;

public class AlertMetricCatalogSourceTests
{
    [Theory]
    [InlineData("Revenue", "IncomeStatement")]
    [InlineData("revenue", "IncomeStatement")]
    [InlineData("MarketCap", "KeyMetrics")]
    public void GetSourceForMetric_KnownMetric_ReturnsSource(string metric, string expected)
    {
        AlertMetricCatalog.GetSourceForMetric(metric).Should().Be(expected);
    }

    [Fact]
    public void GetSourceForMetric_CrossSourceMetric_ReturnsFirstSource()
    {
        // CurrentRatio is on both KeyMetrics and Ratios; KeyMetrics comes first in the catalog order.
        AlertMetricCatalog.GetSourceForMetric("CurrentRatio").Should().Be("KeyMetrics");
    }

    [Theory]
    [InlineData("MadeUpMetric")]
    [InlineData("RevenueYoyGrowth")] // growth fields are excluded from the catalog
    [InlineData("")]
    [InlineData(null)]
    public void GetSourceForMetric_UnknownOrExcluded_ReturnsNull(string? metric)
    {
        AlertMetricCatalog.GetSourceForMetric(metric).Should().BeNull();
    }

    [Fact]
    public void EveryCatalogMetric_ResolvesAsDecimalPropertyOnItsSourceEntity()
    {
        // Guards the evaluator's EF.Property(entity, metricName) read: every alertable metric name (derived
        // from the DTOs) MUST exist as a decimal property on its source ENTITY, or the read throws at eval time.
        var entityBySource = new Dictionary<string, Type>
        {
            ["IncomeStatement"] = typeof(IncomeStatement),
            ["BalanceSheet"] = typeof(BalanceSheet),
            ["CashFlowStatement"] = typeof(CashFlowStatement),
            ["KeyMetrics"] = typeof(KeyMetrics),
            ["Ratios"] = typeof(Ratios),
        };

        var unresolved = new List<string>();
        foreach (var group in AlertMetricCatalog.GetGroups())
        {
            var entity = entityBySource[group.Source];
            foreach (var metric in group.Metrics)
            {
                var prop = entity.GetProperty(metric);
                var isDecimal = prop is not null
                    && (Nullable.GetUnderlyingType(prop.PropertyType) ?? prop.PropertyType) == typeof(decimal);
                if (!isDecimal) unresolved.Add($"{group.Source}.{metric}");
            }
        }

        unresolved.Should().BeEmpty(
            "every alertable metric must be a decimal property on its source entity so EF.Property(entity, name) resolves");
    }
}
