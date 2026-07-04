using FluentAssertions;
using MarketPal.Application.Alerts;

namespace MarketPal.Application.Tests.Alerts;

public class AlertMetricCatalogTests
{
    [Theory]
    [InlineData("Revenue", "Revenue")]
    [InlineData("revenue", "Revenue")]
    [InlineData("  NETINCOME  ", "NetIncome")]
    public void Canonicalize_KnownMetric_ReturnsCanonicalCasing(string input, string expected)
    {
        AlertMetricCatalog.Canonicalize(input).Should().Be(expected);
    }

    [Theory]
    [InlineData("MadeUpMetric")]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Canonicalize_UnknownOrEmpty_ReturnsNull(string? input)
    {
        AlertMetricCatalog.Canonicalize(input).Should().BeNull();
    }

    [Fact]
    public void Canonicalize_YoyGrowthField_ReturnsNull()
    {
        // *YoyGrowth fields are deliberately excluded from the alertable catalog.
        AlertMetricCatalog.Canonicalize("RevenueYoyGrowth").Should().BeNull();
    }

    [Fact]
    public void GetGroups_ReturnsTheFivePeriodSources()
    {
        var sources = AlertMetricCatalog.GetGroups().Select(g => g.Source);

        sources.Should().BeEquivalentTo(
            "IncomeStatement", "BalanceSheet", "CashFlowStatement", "KeyMetrics", "Ratios");
    }

    [Fact]
    public void GetGroups_IncomeStatement_HasRealMetricsButNoGrowthOrMetadata()
    {
        var income = AlertMetricCatalog.GetGroups().Single(g => g.Source == "IncomeStatement");

        income.Metrics.Should().Contain("Revenue").And.Contain("NetIncome");
        income.Metrics.Should().NotContain(m => m.EndsWith("YoyGrowth"));
        income.Metrics.Should().NotContain("Period").And.NotContain("FiscalYear").And.NotContain("ReportedCurrency");
    }

    [Fact]
    public void Canonicalize_MetricOnMultipleSources_ResolvesOnceWithoutThrowing()
    {
        // CurrentRatio is a decimal? on both KeyMetricsDto and RatiosDto. The TryAdd dedupe must not throw
        // and must still resolve the name to its single canonical form; both groups still list it.
        AlertMetricCatalog.Canonicalize("currentratio").Should().Be("CurrentRatio");

        var groups = AlertMetricCatalog.GetGroups();
        groups.Single(g => g.Source == "KeyMetrics").Metrics.Should().Contain("CurrentRatio");
        groups.Single(g => g.Source == "Ratios").Metrics.Should().Contain("CurrentRatio");
    }
}
