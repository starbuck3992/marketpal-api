using FluentAssertions;
using MarketPal.Application.Auth.Commands.LinkEmail;
using MarketPal.Application.Common.Interfaces;
using MarketPal.Domain.Auth;
using Moq;

namespace MarketPal.Application.Tests.Auth.Commands;

public class LinkEmailHandlerTests
{
    private readonly Mock<IUserRepository> _users = new();
    private readonly Mock<ISubscriptionRepository> _subscriptions = new();
    private readonly Mock<IPasswordHasher> _hasher = new();
    private readonly Mock<IJwtService> _jwt = new();
    private readonly Guid _userId = Guid.NewGuid();

    private LinkEmailHandler CreateHandler() =>
        new(_users.Object, _subscriptions.Object, _hasher.Object, _jwt.Object);

    private User DiscordOnlyUser() =>
        new() { Id = _userId, Username = "cooluser", DiscordId = "111222333" };

    private LinkEmailCommand Cmd(string email = "new@example.com", string password = "password1") =>
        new(_userId, email, password);

    [Fact]
    public async Task Handle_UserNotFound_ReturnsUserNotFound()
    {
        _users.Setup(r => r.GetByIdAsync(_userId, It.IsAny<CancellationToken>())).ReturnsAsync((User?)null);

        var result = await CreateHandler().Handle(Cmd(), CancellationToken.None);

        result.Outcome.Should().Be(LinkEmailOutcome.UserNotFound);
        _users.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_AccountAlreadyHasEmail_ReturnsAlreadyHasEmail()
    {
        var user = DiscordOnlyUser();
        user.Email = "existing@example.com";
        _users.Setup(r => r.GetByIdAsync(_userId, It.IsAny<CancellationToken>())).ReturnsAsync(user);

        var result = await CreateHandler().Handle(Cmd(), CancellationToken.None);

        result.Outcome.Should().Be(LinkEmailOutcome.AlreadyHasEmail);
        _users.Verify(r => r.GetByEmailAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_InvalidEmail_ReturnsInvalidEmail()
    {
        _users.Setup(r => r.GetByIdAsync(_userId, It.IsAny<CancellationToken>())).ReturnsAsync(DiscordOnlyUser());

        var result = await CreateHandler().Handle(Cmd(email: "not-an-email"), CancellationToken.None);

        result.Outcome.Should().Be(LinkEmailOutcome.InvalidEmail);
        _users.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_WeakPassword_ReturnsWeakPassword()
    {
        _users.Setup(r => r.GetByIdAsync(_userId, It.IsAny<CancellationToken>())).ReturnsAsync(DiscordOnlyUser());

        var result = await CreateHandler().Handle(Cmd(password: "short"), CancellationToken.None);

        result.Outcome.Should().Be(LinkEmailOutcome.WeakPassword);
    }

    [Fact]
    public async Task Handle_EmailTakenByAnotherUser_ReturnsEmailAlreadyUsed()
    {
        _users.Setup(r => r.GetByIdAsync(_userId, It.IsAny<CancellationToken>())).ReturnsAsync(DiscordOnlyUser());
        _users.Setup(r => r.GetByEmailAsync("new@example.com", It.IsAny<CancellationToken>()))
              .ReturnsAsync(new User { Id = Guid.NewGuid(), Username = "someoneelse" });

        var result = await CreateHandler().Handle(Cmd(), CancellationToken.None);

        result.Outcome.Should().Be(LinkEmailOutcome.EmailAlreadyUsed);
        _users.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_Valid_LinksNormalizedEmailAndHashedPassword()
    {
        var user = DiscordOnlyUser();
        _users.Setup(r => r.GetByIdAsync(_userId, It.IsAny<CancellationToken>())).ReturnsAsync(user);
        _users.Setup(r => r.GetByEmailAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync((User?)null);
        _hasher.Setup(h => h.Hash("password1")).Returns("hashed-pw");
        _jwt.Setup(j => j.GenerateToken(_userId, "111222333")).Returns("jwt-token");

        // Leading/trailing space + mixed case must be normalized before storage.
        var result = await CreateHandler().Handle(Cmd(email: "  New@Example.com  "), CancellationToken.None);

        result.Outcome.Should().Be(LinkEmailOutcome.Linked);
        result.Token.Should().Be("jwt-token");
        result.User!.Email.Should().Be("new@example.com");
        user.Email.Should().Be("new@example.com");
        user.PasswordHash.Should().Be("hashed-pw");
        _users.Verify(r => r.UpdateRange(It.IsAny<List<User>>()), Times.Once);
        _users.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}
