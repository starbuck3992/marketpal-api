using FluentAssertions;
using MarketPal.Application.Alerts;
using MarketPal.Application.Auth.Queries.GetCurrentUser;
using MarketPal.Application.Common.Interfaces;
using MarketPal.Domain.Auth;
using MarketPal.Domain.Billing;
using Moq;

namespace MarketPal.Application.Tests.Auth.Queries;

public class GetCurrentUserHandlerTests
{
    private readonly Mock<IUserRepository> _users = new();
    private readonly Mock<ISubscriptionRepository> _subs = new();
    private readonly Mock<IAlertLimitService> _limits = new();
    private readonly Guid _userId = Guid.NewGuid();

    private GetCurrentUserHandler CreateHandler() => new(_users.Object, _subs.Object, _limits.Object);

    [Fact]
    public async Task Handle_UserNotFound_ReturnsNull()
    {
        _users.Setup(u => u.GetByIdAsync(_userId, It.IsAny<CancellationToken>())).ReturnsAsync((User?)null);

        var result = await CreateHandler().Handle(new GetCurrentUserQuery(_userId), CancellationToken.None);

        result.Should().BeNull();
    }

    [Fact]
    public async Task Handle_PopulatesAlertLimitFromEffectivePlan()
    {
        _users.Setup(u => u.GetByIdAsync(_userId, It.IsAny<CancellationToken>()))
              .ReturnsAsync(new User { Id = _userId, Username = "u" });
        _subs.Setup(s => s.GetByUserIdAsync(_userId, It.IsAny<CancellationToken>())).ReturnsAsync((Subscription?)null);
        _limits.Setup(l => l.LimitFor(It.IsAny<SubscriptionPlan?>())).Returns(20);

        var result = await CreateHandler().Handle(new GetCurrentUserQuery(_userId), CancellationToken.None);

        result!.AlertLimit.Should().Be(20);
    }
}
