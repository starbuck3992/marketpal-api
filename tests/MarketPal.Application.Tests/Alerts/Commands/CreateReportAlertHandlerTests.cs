using FluentAssertions;
using MarketPal.Application.Alerts;
using MarketPal.Application.Alerts.Commands.CreateReportAlert;
using MarketPal.Application.Common.Interfaces;
using MarketPal.Domain.Alerts;
using Moq;

namespace MarketPal.Application.Tests.Alerts.Commands;

public class CreateReportAlertHandlerTests
{
    private readonly Mock<IStockRepository> _stocks = new();
    private readonly Mock<IAlertRepository> _alerts = new();
    private readonly Mock<IUserRepository> _users = new();
    private readonly Mock<IAlertLimitService> _limits = new();
    private readonly Guid _userId = Guid.NewGuid();
    private readonly Guid _stockId = Guid.NewGuid();

    public CreateReportAlertHandlerTests()
    {
        _limits.Setup(l => l.TotalAlertCap).Returns(100);
        _limits.Setup(l => l.CanEnableMoreAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync(true);
        // Default: the user has both channels linked, so channel validation passes unless a test overrides it.
        _users.Setup(u => u.GetChannelLinksAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
              .ReturnsAsync(new UserChannelLinks(true, true));
    }

    private CreateReportAlertHandler CreateHandler() => new(_stocks.Object, _alerts.Object, _users.Object, _limits.Object);

    private CreateReportAlertCommand ValidCommand(string? name = "AAPL earnings") =>
        new(_userId, "AAPL", "Earnings", ["Email"], name);

    private void SetupHappyPath()
    {
        _stocks.Setup(s => s.GetTickerIdMapAsync(It.IsAny<IEnumerable<string>>(), It.IsAny<CancellationToken>()))
               .ReturnsAsync(new Dictionary<string, Guid> { ["AAPL"] = _stockId });
        _alerts.Setup(a => a.CountByUserIdAsync(_userId, It.IsAny<CancellationToken>())).ReturnsAsync(0);
        _alerts.Setup(a => a.ExistsByNameAsync(_userId, It.IsAny<string>(), null, It.IsAny<CancellationToken>()))
               .ReturnsAsync(false);
        _alerts.Setup(a => a.ReportAlertExistsAsync(_userId, _stockId, It.IsAny<ReportEventType>(), It.IsAny<CancellationToken>()))
               .ReturnsAsync(false);
        _alerts.Setup(a => a.TryInsertAsync(It.IsAny<Alert>(), It.IsAny<CancellationToken>())).ReturnsAsync(true);
    }

    [Fact]
    public async Task Handle_ValidRequest_CreatesAlert()
    {
        SetupHappyPath();

        var result = await CreateHandler().Handle(ValidCommand(), CancellationToken.None);

        result.Outcome.Should().Be(CreateReportAlertOutcome.Created);
        result.AlertId.Should().NotBeNull();
        _alerts.Verify(a => a.TryInsertAsync(It.Is<Alert>(x =>
            x.Type == AlertType.ReportEvent
            && x.EventType == ReportEventType.Earnings
            && x.MetricName == null
            && x.DeliveryChannels == "Email"), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_ChosenChannelNotLinked_ReturnsChannelNotLinkedWithoutInserting()
    {
        SetupHappyPath();
        // ValidCommand asks for Email, but the account has no email linked.
        _users.Setup(u => u.GetChannelLinksAsync(_userId, It.IsAny<CancellationToken>()))
              .ReturnsAsync(new UserChannelLinks(HasEmail: false, HasDiscord: true));

        var result = await CreateHandler().Handle(ValidCommand(), CancellationToken.None);

        result.Outcome.Should().Be(CreateReportAlertOutcome.ChannelNotLinked);
        result.Error.Should().Contain("Email");
        _alerts.Verify(a => a.TryInsertAsync(It.IsAny<Alert>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_DefaultCommand_GenerateAiSummaryTrue()
    {
        SetupHappyPath();

        await CreateHandler().Handle(ValidCommand(), CancellationToken.None);

        _alerts.Verify(a => a.TryInsertAsync(It.Is<Alert>(x => x.GenerateAiSummary), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_GenerateAiSummaryFalse_PersistsToggleOff()
    {
        SetupHappyPath();

        var result = await CreateHandler().Handle(ValidCommand() with { GenerateAiSummary = false }, CancellationToken.None);

        result.Outcome.Should().Be(CreateReportAlertOutcome.Created);
        _alerts.Verify(a => a.TryInsertAsync(It.Is<Alert>(x => !x.GenerateAiSummary), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_UnknownEventType_ReturnsInvalidInput()
    {
        // "Filing13F" is reserved / not selectable yet — not a valid ReportEventType.
        var result = await CreateHandler().Handle(ValidCommand() with { EventType = "Filing13F" }, CancellationToken.None);

        result.Outcome.Should().Be(CreateReportAlertOutcome.InvalidInput);
        _alerts.Verify(a => a.TryInsertAsync(It.IsAny<Alert>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_InvalidName_ReturnsInvalidInput()
    {
        var result = await CreateHandler().Handle(ValidCommand(""), CancellationToken.None);

        result.Outcome.Should().Be(CreateReportAlertOutcome.InvalidInput);
    }

    [Fact]
    public async Task Handle_NoDeliveryChannel_ReturnsInvalidInput()
    {
        var result = await CreateHandler().Handle(ValidCommand() with { DeliveryChannels = null }, CancellationToken.None);

        result.Outcome.Should().Be(CreateReportAlertOutcome.InvalidInput);
    }

    [Fact]
    public async Task Handle_UnknownTicker_ReturnsInvalidInput()
    {
        _stocks.Setup(s => s.GetTickerIdMapAsync(It.IsAny<IEnumerable<string>>(), It.IsAny<CancellationToken>()))
               .ReturnsAsync(new Dictionary<string, Guid>());

        var result = await CreateHandler().Handle(ValidCommand(), CancellationToken.None);

        result.Outcome.Should().Be(CreateReportAlertOutcome.InvalidInput);
    }

    [Fact]
    public async Task Handle_AlertLimitReached_ReturnsLimitReached()
    {
        SetupHappyPath();
        _alerts.Setup(a => a.CountByUserIdAsync(_userId, It.IsAny<CancellationToken>())).ReturnsAsync(100);

        var result = await CreateHandler().Handle(ValidCommand(), CancellationToken.None);

        result.Outcome.Should().Be(CreateReportAlertOutcome.LimitReached);
        _alerts.Verify(a => a.TryInsertAsync(It.IsAny<Alert>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_AtEnabledLimit_CreatesDisabled()
    {
        SetupHappyPath();
        _limits.Setup(l => l.CanEnableMoreAsync(_userId, It.IsAny<CancellationToken>())).ReturnsAsync(false);

        var result = await CreateHandler().Handle(ValidCommand(), CancellationToken.None);

        result.Outcome.Should().Be(CreateReportAlertOutcome.Created);
        result.CreatedDisabled.Should().BeTrue();
        _alerts.Verify(a => a.TryInsertAsync(It.Is<Alert>(x => !x.IsEnabled), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_HasEnabledRoom_CreatesEnabled()
    {
        SetupHappyPath(); // CanEnableMore = true by default

        var result = await CreateHandler().Handle(ValidCommand(), CancellationToken.None);

        result.CreatedDisabled.Should().BeFalse();
        _alerts.Verify(a => a.TryInsertAsync(It.Is<Alert>(x => x.IsEnabled), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_DuplicateName_ReturnsDuplicateName()
    {
        SetupHappyPath();
        _alerts.Setup(a => a.ExistsByNameAsync(_userId, It.IsAny<string>(), null, It.IsAny<CancellationToken>()))
               .ReturnsAsync(true);

        var result = await CreateHandler().Handle(ValidCommand(), CancellationToken.None);

        result.Outcome.Should().Be(CreateReportAlertOutcome.DuplicateName);
        _alerts.Verify(a => a.TryInsertAsync(It.IsAny<Alert>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_DuplicateRule_ReturnsDuplicateRule()
    {
        SetupHappyPath();
        _alerts.Setup(a => a.ReportAlertExistsAsync(_userId, _stockId, It.IsAny<ReportEventType>(), It.IsAny<CancellationToken>()))
               .ReturnsAsync(true);

        var result = await CreateHandler().Handle(ValidCommand(), CancellationToken.None);

        result.Outcome.Should().Be(CreateReportAlertOutcome.DuplicateRule);
        _alerts.Verify(a => a.TryInsertAsync(It.IsAny<Alert>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_LosesInsertRace_ReturnsConflict()
    {
        SetupHappyPath();
        _alerts.Setup(a => a.TryInsertAsync(It.IsAny<Alert>(), It.IsAny<CancellationToken>())).ReturnsAsync(false);

        var result = await CreateHandler().Handle(ValidCommand(), CancellationToken.None);

        result.Outcome.Should().Be(CreateReportAlertOutcome.DuplicateRule);
    }
}
