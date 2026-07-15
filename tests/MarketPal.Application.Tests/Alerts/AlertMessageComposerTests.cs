using FluentAssertions;
using MarketPal.Application.Alerts;
using MarketPal.Domain.Alerts;
using MarketPal.Domain.Auth;

namespace MarketPal.Application.Tests.Alerts;

public class AlertMessageComposerTests
{
    private static AlertFire MetricFire(string alertName = "My metric alert")
    {
        var alert = AlertTestFactory.MetricAlert(Guid.NewGuid(), AlertTestFactory.StockWith("AAPL"), alertName);
        return new AlertFire
        {
            Id = Guid.NewGuid(),
            AlertId = alert.Id,
            Alert = alert,
            UserId = alert.UserId,
            EventKey = "metric:x:2025:FY",
            DeliveryChannelsSnapshot = "Email",
            ObservedValue = 2_000_000_000m,
            ThresholdValueAtFire = 1_500_000_000m,
            FiredForPeriod = "FY-2025",
            TriggeredAt = DateTime.UtcNow
        };
    }

    private static AlertFire EarningsFire()
    {
        var alert = AlertTestFactory.ReportAlert(Guid.NewGuid(), AlertTestFactory.StockWith("AAPL"));
        return new AlertFire
        {
            Id = Guid.NewGuid(),
            AlertId = alert.Id,
            Alert = alert,
            UserId = alert.UserId,
            EventKey = "earnings:x:2026-02-01",
            DeliveryChannelsSnapshot = "Email",
            FiredForPeriod = "2026-02-01",
            TriggeredAt = DateTime.UtcNow
        };
    }

    [Fact]
    public void Compose_MetricAlertEnglish_BuildsSubjectValuesAndOperator()
    {
        var message = AlertMessageComposer.Compose(MetricFire(), UserLanguages.English);

        message.EmailSubject.Should().Be("AAPL: Revenue crossed your threshold");
        message.Discord.Title.Should().Be("AAPL: Revenue crossed your threshold");
        message.Discord.Description.Should().Contain("2B").And.Contain("> 1.5B").And.Contain("FY-2025");
        message.Discord.Fields.Should().Contain(f => f.Name == "Your threshold" && f.Value == "> 1.5B");
        message.EmailHtml.Should().Contain("2B").And.Contain("FY-2025");
    }

    [Fact]
    public void Compose_MetricAlertCzech_LocalizesProse()
    {
        var message = AlertMessageComposer.Compose(MetricFire(), UserLanguages.Czech);

        message.EmailSubject.Should().Be("AAPL: Revenue protnul váš práh");
        message.Discord.Description.Should().Contain("váš práh");
        message.Discord.Fields.Should().Contain(f => f.Name == "Váš práh");
    }

    [Fact]
    public void Compose_AlertNameWithHtml_IsEncodedInEmail()
    {
        // The alert name is user-supplied — it must never inject markup into the email.
        var message = AlertMessageComposer.Compose(MetricFire("<script>alert(1)</script>"), UserLanguages.English);

        message.EmailHtml.Should().NotContain("<script>");
        message.EmailHtml.Should().Contain("&lt;script&gt;");
    }

    [Fact]
    public void Compose_EarningsWithEnrichment_IncludesNumbersAndAiSummary()
    {
        var enrichment = new EarningsEnrichment(
            EpsActual: 1.64m, EpsEstimated: 1.60m, EpsSurprisePct: 2.5m,
            RevenueActual: 402_000_000_000m, RevenueEstimated: 400_000_000_000m, RevenueSurprisePct: 0.5m);

        var message = AlertMessageComposer.Compose(EarningsFire(), UserLanguages.English, enrichment, "Solid quarter overall.");

        message.EmailSubject.Should().Be("AAPL: earnings results are out");
        message.Discord.Description.Should().Contain("1.64").And.Contain("est. 1.6").And.Contain("+2.5%");
        message.Discord.Description.Should().Contain("402B").And.Contain("Solid quarter overall.");
        message.Discord.Fields.Should().Contain(f => f.Name == "EPS");
        message.EmailHtml.Should().Contain("AI summary").And.Contain("Solid quarter overall.");
    }

    [Fact]
    public void Compose_EarningsCzech_LocalizesLabels()
    {
        var enrichment = new EarningsEnrichment(1.64m, 1.60m, 2.5m, null, null, null);

        var message = AlertMessageComposer.Compose(EarningsFire(), UserLanguages.Czech, enrichment);

        message.EmailSubject.Should().Contain("výsledky hospodaření");
        message.Discord.Description.Should().Contain("odhad 1.6");
    }

    [Fact]
    public void Compose_EarningsWithoutEnrichment_StillProducesMessage()
    {
        var message = AlertMessageComposer.Compose(EarningsFire(), UserLanguages.English);

        message.EmailSubject.Should().Be("AAPL: earnings results are out");
        message.Discord.Description.Should().Contain("reported earnings for 2026-02-01");
        message.EmailHtml.Should().NotContain("AI summary");
    }

    [Fact]
    public void Compose_NegativeSurprise_HasNoPlusSign()
    {
        var enrichment = new EarningsEnrichment(1.50m, 1.60m, -6.25m, null, null, null);

        var message = AlertMessageComposer.Compose(EarningsFire(), UserLanguages.English, enrichment);

        message.Discord.Description.Should().Contain("-6.25%").And.NotContain("+-6.25%");
    }

    [Fact]
    public void Compose_InsiderAlert_BuildsFilingMessage()
    {
        var alert = AlertTestFactory.ReportAlert(Guid.NewGuid(), AlertTestFactory.StockWith("MSFT"));
        alert.EventType = ReportEventType.Insider;
        var fire = new AlertFire
        {
            Id = Guid.NewGuid(),
            AlertId = alert.Id,
            Alert = alert,
            UserId = alert.UserId,
            EventKey = "insider:t",
            DeliveryChannelsSnapshot = "Discord",
            TriggeredAt = DateTime.UtcNow
        };

        var message = AlertMessageComposer.Compose(fire, UserLanguages.English);

        message.EmailSubject.Should().Be("MSFT: new insider filing");
        message.Discord.Description.Should().Contain("Form 4/5");
    }

    [Fact]
    public void Compose_InsiderWithAiText_IncludesAiSection()
    {
        var alert = AlertTestFactory.ReportAlert(Guid.NewGuid(), AlertTestFactory.StockWith("MSFT"));
        alert.EventType = ReportEventType.Insider;
        var fire = new AlertFire
        {
            Id = Guid.NewGuid(), AlertId = alert.Id, Alert = alert, UserId = alert.UserId,
            EventKey = "insider:t", DeliveryChannelsSnapshot = "Discord", TriggeredAt = DateTime.UtcNow
        };

        var message = AlertMessageComposer.Compose(fire, UserLanguages.English, null, "Cluster of insider buys.");

        message.EmailSubject.Should().Be("MSFT: new insider filing");
        message.Discord.Description.Should().Contain("Form 4/5").And.Contain("Cluster of insider buys.");
        message.EmailHtml.Should().Contain("AI summary").And.Contain("Cluster of insider buys.");
    }

    [Fact]
    public void Compose_NullObservedValue_RendersDash()
    {
        var fire = MetricFire();
        fire.ObservedValue = null;

        var message = AlertMessageComposer.Compose(fire, UserLanguages.English);

        message.Discord.Fields.Should().Contain(f => f.Name == "Value" && f.Value == "—");
    }
}
