using FluentAssertions;
using MarketPal.Application.Alerts;
using MarketPal.Application.Alerts.Commands.UpdateAlert;
using MarketPal.Application.Common.Interfaces;
using MarketPal.Domain.Alerts;
using Moq;

namespace MarketPal.Application.Tests.Alerts.Commands;

public class UpdateAlertHandlerTests
{
    private readonly Mock<IAlertRepository> _alerts = new();
    private readonly Mock<IUserRepository> _users = new();
    private readonly Mock<IAlertLimitService> _limits = new();
    private readonly Guid _userId = Guid.NewGuid();

    public UpdateAlertHandlerTests()
    {
        // Default: room to enable. Tier-limit-specific behavior is covered in the new tests.
        _limits.Setup(l => l.CanEnableMoreAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync(true);
        // Default: the user has both channels linked, so channel validation passes unless a test overrides it.
        _users.Setup(u => u.GetChannelLinksAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
              .ReturnsAsync(new UserChannelLinks(true, true));
    }

    private UpdateAlertHandler CreateHandler() => new(_alerts.Object, _users.Object, _limits.Object);

    [Fact]
    public async Task Handle_AlertNotFound_ReturnsNotFound()
    {
        _alerts.Setup(a => a.GetByIdForUserAsync(It.IsAny<Guid>(), _userId, It.IsAny<bool>(), It.IsAny<CancellationToken>()))
               .ReturnsAsync((Alert?)null);

        var result = await CreateHandler().Handle(
            new UpdateAlertCommand(_userId, Guid.NewGuid(), "New name", null, null), CancellationToken.None);

        result.Outcome.Should().Be(UpdateAlertOutcome.NotFound);
        _alerts.Verify(a => a.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_ValidNameChange_UpdatesAndReturnsDto()
    {
        var stock = AlertTestFactory.StockWith("AAPL");
        var alert = AlertTestFactory.MetricAlert(_userId, stock, "Old name");
        _alerts.Setup(a => a.GetByIdForUserAsync(alert.Id, _userId, It.IsAny<bool>(), It.IsAny<CancellationToken>())).ReturnsAsync(alert);
        _alerts.Setup(a => a.ExistsByNameAsync(_userId, "New name", alert.Id, It.IsAny<CancellationToken>())).ReturnsAsync(false);

        var result = await CreateHandler().Handle(
            new UpdateAlertCommand(_userId, alert.Id, "New name", null, null), CancellationToken.None);

        result.Outcome.Should().Be(UpdateAlertOutcome.Updated);
        result.Alert!.Name.Should().Be("New name");
        alert.Name.Should().Be("New name");
        _alerts.Verify(a => a.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_DuplicateName_ReturnsDuplicateName()
    {
        var stock = AlertTestFactory.StockWith("AAPL");
        var alert = AlertTestFactory.MetricAlert(_userId, stock, "Old name");
        _alerts.Setup(a => a.GetByIdForUserAsync(alert.Id, _userId, It.IsAny<bool>(), It.IsAny<CancellationToken>())).ReturnsAsync(alert);
        _alerts.Setup(a => a.ExistsByNameAsync(_userId, "Taken", alert.Id, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var result = await CreateHandler().Handle(
            new UpdateAlertCommand(_userId, alert.Id, "Taken", null, null), CancellationToken.None);

        result.Outcome.Should().Be(UpdateAlertOutcome.DuplicateName);
        _alerts.Verify(a => a.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_NameUnchanged_SkipsDuplicateCheck()
    {
        var stock = AlertTestFactory.StockWith("AAPL");
        var alert = AlertTestFactory.MetricAlert(_userId, stock, "Same name");
        _alerts.Setup(a => a.GetByIdForUserAsync(alert.Id, _userId, It.IsAny<bool>(), It.IsAny<CancellationToken>())).ReturnsAsync(alert);

        var result = await CreateHandler().Handle(
            new UpdateAlertCommand(_userId, alert.Id, "Same name", null, null), CancellationToken.None);

        result.Outcome.Should().Be(UpdateAlertOutcome.Updated);
        _alerts.Verify(a => a.ExistsByNameAsync(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<Guid?>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Handle_EnableWhenAtLimit_ReturnsEnabledLimitReached()
    {
        var alert = AlertTestFactory.MetricAlert(_userId, AlertTestFactory.StockWith("AAPL"));
        alert.IsEnabled = false;
        _alerts.Setup(a => a.GetByIdForUserAsync(alert.Id, _userId, It.IsAny<bool>(), It.IsAny<CancellationToken>())).ReturnsAsync(alert);
        _limits.Setup(l => l.CanEnableMoreAsync(_userId, It.IsAny<CancellationToken>())).ReturnsAsync(false);

        var result = await CreateHandler().Handle(
            new UpdateAlertCommand(_userId, alert.Id, null, IsEnabled: true, null), CancellationToken.None);

        result.Outcome.Should().Be(UpdateAlertOutcome.EnabledLimitReached);
        alert.IsEnabled.Should().BeFalse();
        _alerts.Verify(a => a.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_EnableWithRoom_Enables()
    {
        var alert = AlertTestFactory.MetricAlert(_userId, AlertTestFactory.StockWith("AAPL"));
        alert.IsEnabled = false;
        _alerts.Setup(a => a.GetByIdForUserAsync(alert.Id, _userId, It.IsAny<bool>(), It.IsAny<CancellationToken>())).ReturnsAsync(alert);

        var result = await CreateHandler().Handle(
            new UpdateAlertCommand(_userId, alert.Id, null, IsEnabled: true, null), CancellationToken.None);

        result.Outcome.Should().Be(UpdateAlertOutcome.Updated);
        alert.IsEnabled.Should().BeTrue();
    }

    [Fact]
    public async Task Handle_Disable_DoesNotCheckLimit()
    {
        var alert = AlertTestFactory.MetricAlert(_userId, AlertTestFactory.StockWith("AAPL"));
        alert.IsEnabled = true;
        _alerts.Setup(a => a.GetByIdForUserAsync(alert.Id, _userId, It.IsAny<bool>(), It.IsAny<CancellationToken>())).ReturnsAsync(alert);

        var result = await CreateHandler().Handle(
            new UpdateAlertCommand(_userId, alert.Id, null, IsEnabled: false, null), CancellationToken.None);

        result.Outcome.Should().Be(UpdateAlertOutcome.Updated);
        alert.IsEnabled.Should().BeFalse();
        _limits.Verify(l => l.CanEnableMoreAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_EnableAlreadyEnabled_DoesNotCheckLimit()
    {
        var alert = AlertTestFactory.MetricAlert(_userId, AlertTestFactory.StockWith("AAPL"));
        alert.IsEnabled = true;
        _alerts.Setup(a => a.GetByIdForUserAsync(alert.Id, _userId, It.IsAny<bool>(), It.IsAny<CancellationToken>())).ReturnsAsync(alert);

        var result = await CreateHandler().Handle(
            new UpdateAlertCommand(_userId, alert.Id, null, IsEnabled: true, null), CancellationToken.None);

        result.Outcome.Should().Be(UpdateAlertOutcome.Updated);
        _limits.Verify(l => l.CanEnableMoreAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_GenerateAiSummaryProvided_Applied()
    {
        var alert = AlertTestFactory.ReportAlert(_userId, AlertTestFactory.StockWith("AAPL"));
        alert.GenerateAiSummary = true;
        _alerts.Setup(a => a.GetByIdForUserAsync(alert.Id, _userId, It.IsAny<bool>(), It.IsAny<CancellationToken>())).ReturnsAsync(alert);

        var result = await CreateHandler().Handle(
            new UpdateAlertCommand(_userId, alert.Id, null, null, null, GenerateAiSummary: false), CancellationToken.None);

        result.Outcome.Should().Be(UpdateAlertOutcome.Updated);
        alert.GenerateAiSummary.Should().BeFalse();
    }

    [Fact]
    public async Task Handle_GenerateAiSummaryNull_LeavesToggleUnchanged()
    {
        var alert = AlertTestFactory.ReportAlert(_userId, AlertTestFactory.StockWith("AAPL"));
        alert.GenerateAiSummary = true;
        _alerts.Setup(a => a.GetByIdForUserAsync(alert.Id, _userId, It.IsAny<bool>(), It.IsAny<CancellationToken>())).ReturnsAsync(alert);

        await CreateHandler().Handle(
            new UpdateAlertCommand(_userId, alert.Id, null, null, null, GenerateAiSummary: null), CancellationToken.None);

        alert.GenerateAiSummary.Should().BeTrue();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Handle_EmptyName_ReturnsInvalidInput(string name)
    {
        var alert = AlertTestFactory.MetricAlert(_userId, AlertTestFactory.StockWith("AAPL"));
        _alerts.Setup(a => a.GetByIdForUserAsync(alert.Id, _userId, It.IsAny<bool>(), It.IsAny<CancellationToken>())).ReturnsAsync(alert);

        var result = await CreateHandler().Handle(
            new UpdateAlertCommand(_userId, alert.Id, name, null, null), CancellationToken.None);

        result.Outcome.Should().Be(UpdateAlertOutcome.InvalidInput);
        _alerts.Verify(a => a.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_NameTooLong_ReturnsInvalidInput()
    {
        var alert = AlertTestFactory.MetricAlert(_userId, AlertTestFactory.StockWith("AAPL"));
        _alerts.Setup(a => a.GetByIdForUserAsync(alert.Id, _userId, It.IsAny<bool>(), It.IsAny<CancellationToken>())).ReturnsAsync(alert);

        var result = await CreateHandler().Handle(
            new UpdateAlertCommand(_userId, alert.Id, new string('x', 101), null, null), CancellationToken.None);

        result.Outcome.Should().Be(UpdateAlertOutcome.InvalidInput);
        _alerts.Verify(a => a.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_InvalidChannel_ReturnsInvalidInput()
    {
        var stock = AlertTestFactory.StockWith("AAPL");
        var alert = AlertTestFactory.MetricAlert(_userId, stock);
        _alerts.Setup(a => a.GetByIdForUserAsync(alert.Id, _userId, It.IsAny<bool>(), It.IsAny<CancellationToken>())).ReturnsAsync(alert);

        var result = await CreateHandler().Handle(
            new UpdateAlertCommand(_userId, alert.Id, null, null, ["Sms"]), CancellationToken.None);

        result.Outcome.Should().Be(UpdateAlertOutcome.InvalidInput);
        _alerts.Verify(a => a.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_ChangeToUnlinkedChannel_ReturnsChannelNotLinkedWithoutSaving()
    {
        var stock = AlertTestFactory.StockWith("AAPL");
        var alert = AlertTestFactory.MetricAlert(_userId, stock);
        _alerts.Setup(a => a.GetByIdForUserAsync(alert.Id, _userId, It.IsAny<bool>(), It.IsAny<CancellationToken>())).ReturnsAsync(alert);
        // Valid channel, but the account has no Discord linked.
        _users.Setup(u => u.GetChannelLinksAsync(_userId, It.IsAny<CancellationToken>()))
              .ReturnsAsync(new UserChannelLinks(HasEmail: true, HasDiscord: false));

        var result = await CreateHandler().Handle(
            new UpdateAlertCommand(_userId, alert.Id, null, null, ["Discord"]), CancellationToken.None);

        result.Outcome.Should().Be(UpdateAlertOutcome.ChannelNotLinked);
        result.Error.Should().Contain("Discord");
        _alerts.Verify(a => a.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_DisableAlert_UpdatesIsEnabled()
    {
        var stock = AlertTestFactory.StockWith("AAPL");
        var alert = AlertTestFactory.MetricAlert(_userId, stock);
        alert.IsEnabled = true;
        _alerts.Setup(a => a.GetByIdForUserAsync(alert.Id, _userId, It.IsAny<bool>(), It.IsAny<CancellationToken>())).ReturnsAsync(alert);

        var result = await CreateHandler().Handle(
            new UpdateAlertCommand(_userId, alert.Id, null, false, null), CancellationToken.None);

        result.Outcome.Should().Be(UpdateAlertOutcome.Updated);
        alert.IsEnabled.Should().BeFalse();
    }
}
