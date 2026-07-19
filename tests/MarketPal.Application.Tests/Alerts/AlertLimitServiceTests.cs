using FluentAssertions;
using MarketPal.Application.Alerts;
using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Common.Settings;
using MarketPal.Domain.Auth;
using MarketPal.Domain.Billing;
using Microsoft.Extensions.Options;
using Moq;

namespace MarketPal.Application.Tests.Alerts;

public class AlertLimitServiceTests
{
    private readonly Mock<IUserRepository> _users = new();
    private readonly Mock<ISubscriptionRepository> _subs = new();
    private readonly Mock<IAlertRepository> _alerts = new();
    private readonly Guid _userId = Guid.NewGuid();

    private static readonly AlertOptions Options = new()
    {
        EnabledLimits = new EnabledLimitsConfig { NoSubscription = 0, Tier1 = 2, Tier2 = 20, Tier3 = 100 },
        TotalAlertCap = 200
    };

    private AlertLimitService CreateService() =>
        new(Microsoft.Extensions.Options.Options.Create(Options), _users.Object, _subs.Object, _alerts.Object);

    private static Subscription ActiveSub(SubscriptionPlan plan) => new()
    {
        Id = Guid.NewGuid(), Plan = plan, Status = SubscriptionStatus.Active,
        StripeCustomerId = "c", StripeSubscriptionId = "s", StripePriceId = "p"
    };

    private void SetupUser(bool patreon, Subscription? sub, int enabledCount)
    {
        _users.Setup(u => u.GetByIdAsync(_userId, It.IsAny<CancellationToken>()))
              .ReturnsAsync(new User { Id = _userId, Username = "u", PatreonMember = patreon });
        _subs.Setup(s => s.GetByUserIdAsync(_userId, It.IsAny<CancellationToken>())).ReturnsAsync(sub);
        _alerts.Setup(a => a.CountEnabledByUserIdAsync(_userId, It.IsAny<CancellationToken>())).ReturnsAsync(enabledCount);
    }

    [Theory]
    [InlineData(null, 0)]
    [InlineData(SubscriptionPlan.Tier1, 2)]
    [InlineData(SubscriptionPlan.Tier2, 20)]
    [InlineData(SubscriptionPlan.Tier3, 100)]
    public void LimitFor_MapsPlanToConfiguredLimit(SubscriptionPlan? plan, int expected)
    {
        CreateService().LimitFor(plan).Should().Be(expected);
    }

    [Fact]
    public void TotalAlertCap_ReturnsConfigured() => CreateService().TotalAlertCap.Should().Be(200);

    [Fact]
    public async Task CanEnableMoreAsync_UserNotFound_ReturnsFalse()
    {
        _users.Setup(u => u.GetByIdAsync(_userId, It.IsAny<CancellationToken>())).ReturnsAsync((User?)null);

        (await CreateService().CanEnableMoreAsync(_userId)).Should().BeFalse();
    }

    [Fact]
    public async Task CanEnableMoreAsync_NoSubscription_ReturnsFalseWithoutCounting()
    {
        SetupUser(patreon: false, sub: null, enabledCount: 0); // limit 0

        (await CreateService().CanEnableMoreAsync(_userId)).Should().BeFalse();
        _alerts.Verify(a => a.CountEnabledByUserIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task CanEnableMoreAsync_BelowTierLimit_ReturnsTrue()
    {
        SetupUser(patreon: false, sub: ActiveSub(SubscriptionPlan.Tier1), enabledCount: 1); // limit 2

        (await CreateService().CanEnableMoreAsync(_userId)).Should().BeTrue();
    }

    [Fact]
    public async Task CanEnableMoreAsync_AtTierLimit_ReturnsFalse()
    {
        SetupUser(patreon: false, sub: ActiveSub(SubscriptionPlan.Tier1), enabledCount: 2); // limit 2

        (await CreateService().CanEnableMoreAsync(_userId)).Should().BeFalse();
    }

    [Fact]
    public async Task CanEnableMoreAsync_PatreonMemberNoSub_UsesTier1Limit()
    {
        SetupUser(patreon: true, sub: null, enabledCount: 1); // Patreon → Tier1 limit 2

        (await CreateService().CanEnableMoreAsync(_userId)).Should().BeTrue();
    }

    [Theory]
    [InlineData(null, 0)]
    [InlineData(SubscriptionPlan.Tier1, 2)]
    [InlineData(SubscriptionPlan.Tier3, 100)]
    public async Task ReconcileEnabledAsync_DisablesExcessKeepingPlanLimit(SubscriptionPlan? plan, int expectedKeep)
    {
        _alerts.Setup(a => a.DisableEnabledExceptNewestAsync(_userId, It.IsAny<int>(), It.IsAny<CancellationToken>()))
               .ReturnsAsync(0);

        await CreateService().ReconcileEnabledAsync(_userId, plan);

        _alerts.Verify(a => a.DisableEnabledExceptNewestAsync(_userId, expectedKeep, It.IsAny<CancellationToken>()), Times.Once);
    }
}
