using MarketPal.Application.Alerts;
using MarketPal.Application.Common;
using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Common.Settings;
using MarketPal.Domain.Auth;
using MarketPal.Domain.Billing;
using Microsoft.Extensions.Options;
using Moq;

namespace MarketPal.Application.Tests.Common;

public class PatreonEntitlementSyncerTests
{
    private readonly Mock<IStripeService> _stripe = new();
    private readonly Mock<ISubscriptionRepository> _subs = new();
    private readonly Mock<IAlertLimitService> _limits = new();
    private readonly StripeOptions _stripeOptions = new()
    {
        Tiers = { [SubscriptionPlan.Tier1] = new TierConfig { Tokens = 200 } }
    };
    private readonly Guid _userId = Guid.NewGuid();

    public PatreonEntitlementSyncerTests()
    {
        _limits.Setup(l => l.ReconcileEnabledAsync(It.IsAny<Guid>(), It.IsAny<SubscriptionPlan?>(), It.IsAny<CancellationToken>()))
               .Returns(Task.CompletedTask);
        _subs.Setup(s => s.GetByUserIdAsync(_userId, It.IsAny<CancellationToken>())).ReturnsAsync((Subscription?)null);
    }

    private PatreonEntitlementSyncer CreateSyncer() =>
        new(_stripe.Object, _subs.Object, _limits.Object, Options.Create(_stripeOptions));

    private User UserWith(bool patreon) => new() { Id = _userId, Username = "u", PatreonMember = patreon };

    [Fact]
    public async Task SyncAsync_LosesPatreonNoStripe_ReconcilesToNoSub()
    {
        await CreateSyncer().SyncAsync(UserWith(patreon: true), nowPatreonMember: false);

        _limits.Verify(l => l.ReconcileEnabledAsync(_userId, null, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task SyncAsync_GainsPatreonNoStripe_ReconcilesToTier1()
    {
        await CreateSyncer().SyncAsync(UserWith(patreon: false), nowPatreonMember: true);

        _limits.Verify(l => l.ReconcileEnabledAsync(_userId, SubscriptionPlan.Tier1, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task SyncAsync_NoChange_DoesNotReconcile()
    {
        await CreateSyncer().SyncAsync(UserWith(patreon: true), nowPatreonMember: true);

        _limits.Verify(l => l.ReconcileEnabledAsync(It.IsAny<Guid>(), It.IsAny<SubscriptionPlan?>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task SyncAsync_HasActiveStripe_DoesNotReconcile()
    {
        // Stripe dominates the effective plan, so a Patreon change must not touch the alert limit.
        _subs.Setup(s => s.GetByUserIdAsync(_userId, It.IsAny<CancellationToken>())).ReturnsAsync(new Subscription
        {
            Id = Guid.NewGuid(), UserId = _userId, Plan = SubscriptionPlan.Tier2, Status = SubscriptionStatus.Active,
            StripeCustomerId = "c", StripeSubscriptionId = "s", StripePriceId = "p"
        });
        _stripe.Setup(x => x.AttachPatreonCouponAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        await CreateSyncer().SyncAsync(UserWith(patreon: false), nowPatreonMember: true);

        _limits.Verify(l => l.ReconcileEnabledAsync(It.IsAny<Guid>(), It.IsAny<SubscriptionPlan?>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
