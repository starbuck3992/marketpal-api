using MarketPal.Application.Alerts;
using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Common.Models.Stripe;
using MarketPal.Application.Common.Settings;
using MarketPal.Application.Subscriptions.Commands.HandleStripeWebhook;
using MarketPal.Domain.Auth;
using MarketPal.Domain.Billing;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;

namespace MarketPal.Application.Tests.Subscriptions;

public class HandleStripeWebhookHandlerTests
{
    private readonly Mock<IStripeService> _stripe = new();
    private readonly Mock<IStripeWebhookEventRepository> _events = new();
    private readonly Mock<ISubscriptionRepository> _subs = new();
    private readonly Mock<IUserRepository> _users = new();
    private readonly Mock<IAlertLimitService> _limits = new();
    private readonly StripeOptions _stripeOptions = new()
    {
        Tiers =
        {
            [SubscriptionPlan.Tier2] = new TierConfig { PriceId = "price_tier2", Tokens = 1000 },
            [SubscriptionPlan.Tier3] = new TierConfig { PriceId = "price_tier3", Tokens = 2000 }
        }
    };
    private readonly Guid _userId = Guid.NewGuid();

    public HandleStripeWebhookHandlerTests()
    {
        _events.Setup(e => e.ExistsByStripeEventIdAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync(false);
        _events.Setup(e => e.SaveChangesAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        _limits.Setup(l => l.ReconcileEnabledAsync(It.IsAny<Guid>(), It.IsAny<SubscriptionPlan?>(), It.IsAny<CancellationToken>()))
               .Returns(Task.CompletedTask);
        _users.Setup(u => u.GetByIdAsync(_userId, It.IsAny<CancellationToken>()))
              .ReturnsAsync(new User { Id = _userId, Username = "u", PatreonMember = false });
    }

    private HandleStripeWebhookHandler CreateHandler() =>
        new(_stripe.Object, _events.Object, _subs.Object, _users.Object, _limits.Object,
            Options.Create(_stripeOptions), Mock.Of<ILogger<HandleStripeWebhookHandler>>());

    // customer.subscription.updated for an existing Tier3 sub, with the given new status + price.
    private void SetupUpdateEvent(string status, string priceId)
    {
        var subData = new StripeSubscriptionData("sub_1", "cus_1", priceId, status, DateTime.UtcNow.AddDays(20), null);
        _stripe.Setup(s => s.ParseWebhookEvent(It.IsAny<string>(), It.IsAny<string>()))
               .Returns(new ParsedStripeEvent("evt_1", "customer.subscription.updated", "{}", subData, null));
        _subs.Setup(s => s.GetByStripeSubscriptionIdAsync("sub_1", It.IsAny<CancellationToken>()))
             .ReturnsAsync(new Subscription
             {
                 Id = Guid.NewGuid(), UserId = _userId, Plan = SubscriptionPlan.Tier3, Status = SubscriptionStatus.Active,
                 StripeCustomerId = "cus_1", StripeSubscriptionId = "sub_1", StripePriceId = "price_tier3"
             });
    }

    [Fact]
    public async Task Handle_SubscriptionLapsesToUnpaid_ReconcilesToNoSub()
    {
        // A lapse arrives as customer.subscription.updated (not deleted). The effective plan for an
        // unpaid, non-Patreon user is null (no-sub) — NOT the price's Tier2 — so excess alerts must be disabled.
        SetupUpdateEvent(status: "unpaid", priceId: "price_tier2");

        await CreateHandler().Handle(new HandleStripeWebhookCommand("{}", "sig"), CancellationToken.None);

        _limits.Verify(l => l.ReconcileEnabledAsync(_userId, null, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_ActiveTierSwitch_ReconcilesToNewTier()
    {
        SetupUpdateEvent(status: "active", priceId: "price_tier2");

        await CreateHandler().Handle(new HandleStripeWebhookCommand("{}", "sig"), CancellationToken.None);

        _limits.Verify(l => l.ReconcileEnabledAsync(_userId, SubscriptionPlan.Tier2, It.IsAny<CancellationToken>()), Times.Once);
    }
}
