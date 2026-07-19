using FluentAssertions;
using MarketPal.Application.Auth.Commands.DeleteAccount;
using MarketPal.Application.Common.Interfaces;
using MarketPal.Domain.Auth;
using MarketPal.Domain.Billing;
using Moq;

namespace MarketPal.Application.Tests.Auth.Commands;

public class DeleteAccountHandlerTests
{
    private readonly Mock<IUserRepository> _users = new();
    private readonly Mock<ISubscriptionRepository> _subscriptions = new();
    private readonly Mock<IAlertRepository> _alerts = new();
    private readonly Guid _userId = Guid.NewGuid();

    private DeleteAccountHandler CreateHandler() => new(_users.Object, _subscriptions.Object, _alerts.Object);

    private User PopulatedUser() => new()
    {
        Id = _userId,
        Username = "realname",
        Email = "real@example.com",
        DiscordId = "12345",
        PasswordHash = "hash",
        GlobalName = "Real Name",
        Avatar = "avatar",
        PatreonMember = true,
        EntitlementSource = EntitlementSource.Patreon,
        TokenBalance = 500
    };

    private Subscription SubWith(SubscriptionStatus status) => new()
    {
        UserId = _userId,
        Plan = SubscriptionPlan.Tier1,
        StripeCustomerId = "cus",
        StripeSubscriptionId = "sub",
        StripePriceId = "price",
        Status = status
    };

    [Fact]
    public async Task Handle_UserNotFound_ReturnsUserNotFound()
    {
        _users.Setup(r => r.GetByIdAsync(_userId, It.IsAny<CancellationToken>())).ReturnsAsync((User?)null);

        var result = await CreateHandler().Handle(new DeleteAccountCommand(_userId), CancellationToken.None);

        result.Outcome.Should().Be(DeleteAccountOutcome.UserNotFound);
        _users.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [InlineData(SubscriptionStatus.Active)]
    [InlineData(SubscriptionStatus.Canceling)]
    [InlineData(SubscriptionStatus.PastDue)]
    public async Task Handle_ActiveSubscription_BlocksDeletionAndLeavesUserUntouched(SubscriptionStatus status)
    {
        var user = PopulatedUser();
        _users.Setup(r => r.GetByIdAsync(_userId, It.IsAny<CancellationToken>())).ReturnsAsync(user);
        _subscriptions.Setup(s => s.GetByUserIdAsync(_userId, It.IsAny<CancellationToken>())).ReturnsAsync(SubWith(status));

        var result = await CreateHandler().Handle(new DeleteAccountCommand(_userId), CancellationToken.None);

        result.Outcome.Should().Be(DeleteAccountOutcome.ActiveSubscription);
        user.Email.Should().Be("real@example.com");
        user.DeletedAt.Should().BeNull();
        _users.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        _alerts.Verify(a => a.DisableAllForUserAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [InlineData(SubscriptionStatus.Canceled)]
    [InlineData(SubscriptionStatus.Incomplete)]
    [InlineData(SubscriptionStatus.Unpaid)]
    public async Task Handle_InactiveSubscription_ProceedsWithDeletion(SubscriptionStatus status)
    {
        var user = PopulatedUser();
        _users.Setup(r => r.GetByIdAsync(_userId, It.IsAny<CancellationToken>())).ReturnsAsync(user);
        _subscriptions.Setup(s => s.GetByUserIdAsync(_userId, It.IsAny<CancellationToken>())).ReturnsAsync(SubWith(status));

        var result = await CreateHandler().Handle(new DeleteAccountCommand(_userId), CancellationToken.None);

        result.Outcome.Should().Be(DeleteAccountOutcome.Deleted);
    }

    [Fact]
    public async Task Handle_NoSubscription_AnonymizesAllIdentifiers()
    {
        var user = PopulatedUser();
        _users.Setup(r => r.GetByIdAsync(_userId, It.IsAny<CancellationToken>())).ReturnsAsync(user);
        _subscriptions.Setup(s => s.GetByUserIdAsync(_userId, It.IsAny<CancellationToken>())).ReturnsAsync((Subscription?)null);

        var result = await CreateHandler().Handle(new DeleteAccountCommand(_userId), CancellationToken.None);

        result.Outcome.Should().Be(DeleteAccountOutcome.Deleted);
        user.DeletedAt.Should().NotBeNull();
        user.Email.Should().StartWith("deleted_").And.NotBe("real@example.com");
        user.DiscordId.Should().StartWith("deleted_");
        user.Username.Should().StartWith("deleted_");
        user.PasswordHash.Should().BeNull();
        user.GlobalName.Should().BeNull();
        user.Avatar.Should().BeNull();
        user.PatreonMember.Should().BeFalse();
        user.EntitlementSource.Should().Be(EntitlementSource.None);
        user.TokenBalance.Should().Be(0);
        _users.Verify(r => r.UpdateRange(It.IsAny<List<User>>()), Times.Once);
        _users.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        _alerts.Verify(a => a.DisableAllForUserAsync(_userId, It.IsAny<CancellationToken>()), Times.Once);
    }
}
