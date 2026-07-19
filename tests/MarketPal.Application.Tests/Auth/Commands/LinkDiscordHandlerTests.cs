using FluentAssertions;
using MarketPal.Application.Alerts;
using MarketPal.Application.Auth.Commands.LinkDiscord;
using MarketPal.Application.Common;
using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Common.Models.DiscordAuthService;
using MarketPal.Application.Common.Settings;
using MarketPal.Domain.Auth;
using MarketPal.Domain.Billing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using Moq;

namespace MarketPal.Application.Tests.Auth.Commands;

public class LinkDiscordHandlerTests
{
    private readonly Mock<IDiscordAuthService> _discord = new();
    private readonly Mock<IUserRepository> _users = new();
    private readonly Mock<ISubscriptionRepository> _subscriptions = new();
    private readonly Mock<IJwtService> _jwt = new();
    private readonly Mock<IStripeService> _stripe = new();
    private readonly Mock<IAlertLimitService> _limits = new();
    private readonly Mock<IConfiguration> _config = new();
    private readonly StripeOptions _stripeOptions = new()
    {
        Tiers = { [SubscriptionPlan.Tier1] = new TierConfig { Tokens = 500 } }
    };
    private readonly Guid _userId = Guid.NewGuid();

    public LinkDiscordHandlerTests()
    {
        _config.Setup(c => c["Discord:GuildId"]).Returns("guild-1");
        _config.Setup(c => c["Discord:RequiredRoleId"]).Returns("role-patreon");
        _limits.Setup(l => l.ReconcileEnabledAsync(It.IsAny<Guid>(), It.IsAny<SubscriptionPlan?>(), It.IsAny<CancellationToken>()))
               .Returns(Task.CompletedTask);
    }

    // Real syncer with mocked deps — it's a concrete class, so we exercise it for real.
    private PatreonEntitlementSyncer Syncer() =>
        new(_stripe.Object, _subscriptions.Object, _limits.Object, Options.Create(_stripeOptions));

    private LinkDiscordHandler CreateHandler() =>
        new(_discord.Object, _users.Object, _subscriptions.Object, _jwt.Object, Syncer(), _config.Object);

    private User EmailOnlyUser() =>
        new() { Id = _userId, Username = "emailuser", Email = "user@example.com" };

    private LinkDiscordCommand Cmd() => new(_userId, "oauth-code", "https://app/callback");

    private void SetupDiscordExchange(string discordId = "999888", List<string>? roles = null)
    {
        _discord.Setup(d => d.ExchangeCodeAsync("oauth-code", "https://app/callback", It.IsAny<CancellationToken>()))
                .ReturnsAsync(new DiscordTokenResponse("access", "Bearer", 3600, "refresh", "identify"));
        _discord.Setup(d => d.GetCurrentUserAsync("access", It.IsAny<CancellationToken>()))
                .ReturnsAsync(new DiscordUserInfo(discordId, "discordname", "Global Name", "avatarhash"));
        _discord.Setup(d => d.GetGuildMemberAsync("access", "guild-1", It.IsAny<CancellationToken>()))
                .ReturnsAsync(roles is null ? null : new DiscordGuildMember(roles));
    }

    [Fact]
    public async Task Handle_UserNotFound_ReturnsUserNotFound()
    {
        _users.Setup(r => r.GetByIdAsync(_userId, It.IsAny<CancellationToken>())).ReturnsAsync((User?)null);

        var result = await CreateHandler().Handle(Cmd(), CancellationToken.None);

        result.Outcome.Should().Be(LinkDiscordOutcome.UserNotFound);
        _discord.Verify(d => d.ExchangeCodeAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()),
                        Times.Never);
    }

    [Fact]
    public async Task Handle_AccountAlreadyHasDiscord_ReturnsAlreadyHasDiscord()
    {
        var user = EmailOnlyUser();
        user.DiscordId = "already-linked";
        _users.Setup(r => r.GetByIdAsync(_userId, It.IsAny<CancellationToken>())).ReturnsAsync(user);

        var result = await CreateHandler().Handle(Cmd(), CancellationToken.None);

        result.Outcome.Should().Be(LinkDiscordOutcome.AlreadyHasDiscord);
        _discord.Verify(d => d.ExchangeCodeAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()),
                        Times.Never);
    }

    [Fact]
    public async Task Handle_DiscordUsedByAnotherUser_ReturnsDiscordAlreadyUsed()
    {
        _users.Setup(r => r.GetByIdAsync(_userId, It.IsAny<CancellationToken>())).ReturnsAsync(EmailOnlyUser());
        SetupDiscordExchange(discordId: "999888");
        _users.Setup(r => r.GetByDiscordIdAsync("999888", It.IsAny<CancellationToken>()))
              .ReturnsAsync(new User { Id = Guid.NewGuid(), Username = "otheruser" });

        var result = await CreateHandler().Handle(Cmd(), CancellationToken.None);

        result.Outcome.Should().Be(LinkDiscordOutcome.DiscordAlreadyUsed);
        _users.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_Valid_LinksDiscordAndKeepsExistingUsername()
    {
        var user = EmailOnlyUser();
        _users.Setup(r => r.GetByIdAsync(_userId, It.IsAny<CancellationToken>())).ReturnsAsync(user);
        SetupDiscordExchange(discordId: "999888", roles: null); // no Patreon role
        _users.Setup(r => r.GetByDiscordIdAsync("999888", It.IsAny<CancellationToken>())).ReturnsAsync((User?)null);
        _jwt.Setup(j => j.GenerateToken(_userId, "999888")).Returns("jwt-token");

        var result = await CreateHandler().Handle(Cmd(), CancellationToken.None);

        result.Outcome.Should().Be(LinkDiscordOutcome.Linked);
        result.Token.Should().Be("jwt-token");
        user.DiscordId.Should().Be("999888");
        user.GlobalName.Should().Be("Global Name");
        user.Avatar.Should().Be("avatarhash");
        user.Username.Should().Be("emailuser");   // preserved, not overwritten by Discord
        user.PatreonMember.Should().BeFalse();
        _users.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_HasPatreonRole_GrantsPatreonEntitlement()
    {
        var user = EmailOnlyUser();
        _users.Setup(r => r.GetByIdAsync(_userId, It.IsAny<CancellationToken>())).ReturnsAsync(user);
        SetupDiscordExchange(discordId: "999888", roles: ["role-patreon"]);
        _users.Setup(r => r.GetByDiscordIdAsync("999888", It.IsAny<CancellationToken>())).ReturnsAsync((User?)null);
        _subscriptions.Setup(s => s.GetByUserIdAsync(_userId, It.IsAny<CancellationToken>()))
                      .ReturnsAsync((Subscription?)null);
        _jwt.Setup(j => j.GenerateToken(_userId, "999888")).Returns("jwt-token");

        var result = await CreateHandler().Handle(Cmd(), CancellationToken.None);

        result.Outcome.Should().Be(LinkDiscordOutcome.Linked);
        user.PatreonMember.Should().BeTrue();
        user.EntitlementSource.Should().Be(EntitlementSource.Patreon);
        user.TokenBalance.Should().Be(500);
    }
}
