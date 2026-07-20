using FluentAssertions;
using MarketPal.Application.Alerts;
using MarketPal.Application.Alerts.Commands.CreateMetricAlert;
using MarketPal.Application.Common.Interfaces;
using MarketPal.Domain.Alerts;
using Moq;

namespace MarketPal.Application.Tests.Alerts.Commands;

public class CreateMetricAlertHandlerTests
{
    private readonly Mock<IStockRepository> _stocks = new();
    private readonly Mock<IAlertRepository> _alerts = new();
    private readonly Mock<IUserRepository> _users = new();
    private readonly Mock<IAlertLimitService> _limits = new();
    private readonly Guid _userId = Guid.NewGuid();
    private readonly Guid _stockId = Guid.NewGuid();

    public CreateMetricAlertHandlerTests()
    {
        _limits.Setup(l => l.TotalAlertCap).Returns(100);
        _limits.Setup(l => l.CanEnableMoreAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync(true);
        // Default: the user has both channels linked, so channel validation passes unless a test overrides it.
        _users.Setup(u => u.GetChannelLinksAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
              .ReturnsAsync(new UserChannelLinks(true, true));
    }

    private CreateMetricAlertHandler CreateHandler() => new(_stocks.Object, _alerts.Object, _users.Object, _limits.Object);

    private CreateMetricAlertCommand ValidCommand(string? name = "AAPL revenue") =>
        new(_userId, "AAPL", "Revenue", "GreaterThan", 1_000_000_000m, "Annual", ["Email"], name);

    private void SetupHappyPath()
    {
        _stocks.Setup(s => s.GetTickerIdMapAsync(It.IsAny<IEnumerable<string>>(), It.IsAny<CancellationToken>()))
               .ReturnsAsync(new Dictionary<string, Guid> { ["AAPL"] = _stockId });
        _alerts.Setup(a => a.CountByUserIdAsync(_userId, It.IsAny<CancellationToken>())).ReturnsAsync(0);
        _alerts.Setup(a => a.ExistsByNameAsync(_userId, It.IsAny<string>(), null, It.IsAny<CancellationToken>()))
               .ReturnsAsync(false);
        _alerts.Setup(a => a.MetricAlertExistsAsync(_userId, _stockId, It.IsAny<string>(),
                   It.IsAny<AlertOperator>(), It.IsAny<decimal>(), It.IsAny<AlertFrequency>(), It.IsAny<CancellationToken>()))
               .ReturnsAsync(false);
        _alerts.Setup(a => a.TryInsertAsync(It.IsAny<Alert>(), It.IsAny<CancellationToken>())).ReturnsAsync(true);
    }

    [Fact]
    public async Task Handle_ValidRequest_CreatesAlert()
    {
        SetupHappyPath();

        var result = await CreateHandler().Handle(ValidCommand(), CancellationToken.None);

        result.Outcome.Should().Be(CreateMetricAlertOutcome.Created);
        result.AlertId.Should().NotBeNull();
        _alerts.Verify(a => a.TryInsertAsync(It.Is<Alert>(x =>
            x.UserId == _userId
            && x.StockId == _stockId
            && x.Type == AlertType.MetricThreshold
            && x.MetricName == "Revenue"
            && x.Operator == AlertOperator.GreaterThan
            && x.Frequency == AlertFrequency.Annual
            && x.DeliveryChannels == "Email"), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Handle_InvalidName_ReturnsInvalidInput(string name)
    {
        var result = await CreateHandler().Handle(ValidCommand(name), CancellationToken.None);

        result.Outcome.Should().Be(CreateMetricAlertOutcome.InvalidInput);
        _alerts.Verify(a => a.TryInsertAsync(It.IsAny<Alert>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_ChosenChannelNotLinked_ReturnsChannelNotLinkedWithoutInserting()
    {
        SetupHappyPath();
        // ValidCommand asks for Email, but the account has no email linked.
        _users.Setup(u => u.GetChannelLinksAsync(_userId, It.IsAny<CancellationToken>()))
              .ReturnsAsync(new UserChannelLinks(HasEmail: false, HasDiscord: true));

        var result = await CreateHandler().Handle(ValidCommand(), CancellationToken.None);

        result.Outcome.Should().Be(CreateMetricAlertOutcome.ChannelNotLinked);
        result.Error.Should().Contain("Email");
        _alerts.Verify(a => a.TryInsertAsync(It.IsAny<Alert>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_UnknownOperator_ReturnsInvalidInput()
    {
        var result = await CreateHandler().Handle(ValidCommand() with { Operator = "AtLeast" }, CancellationToken.None);

        result.Outcome.Should().Be(CreateMetricAlertOutcome.InvalidInput);
        _alerts.Verify(a => a.TryInsertAsync(It.IsAny<Alert>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_UnknownFrequency_ReturnsInvalidInput()
    {
        var result = await CreateHandler().Handle(ValidCommand() with { Frequency = "Daily" }, CancellationToken.None);

        result.Outcome.Should().Be(CreateMetricAlertOutcome.InvalidInput);
    }

    [Fact]
    public async Task Handle_UnknownMetric_ReturnsInvalidInput()
    {
        var result = await CreateHandler().Handle(ValidCommand() with { MetricName = "MadeUpMetric" }, CancellationToken.None);

        result.Outcome.Should().Be(CreateMetricAlertOutcome.InvalidInput);
    }

    [Fact]
    public async Task Handle_NoDeliveryChannel_ReturnsInvalidInput()
    {
        var result = await CreateHandler().Handle(ValidCommand() with { DeliveryChannels = [] }, CancellationToken.None);

        result.Outcome.Should().Be(CreateMetricAlertOutcome.InvalidInput);
    }

    [Fact]
    public async Task Handle_UnknownTicker_ReturnsInvalidInput()
    {
        _stocks.Setup(s => s.GetTickerIdMapAsync(It.IsAny<IEnumerable<string>>(), It.IsAny<CancellationToken>()))
               .ReturnsAsync(new Dictionary<string, Guid>());

        var result = await CreateHandler().Handle(ValidCommand(), CancellationToken.None);

        result.Outcome.Should().Be(CreateMetricAlertOutcome.InvalidInput);
        _alerts.Verify(a => a.TryInsertAsync(It.IsAny<Alert>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_AlertLimitReached_ReturnsLimitReached()
    {
        SetupHappyPath();
        _alerts.Setup(a => a.CountByUserIdAsync(_userId, It.IsAny<CancellationToken>())).ReturnsAsync(100);

        var result = await CreateHandler().Handle(ValidCommand(), CancellationToken.None);

        result.Outcome.Should().Be(CreateMetricAlertOutcome.LimitReached);
        _alerts.Verify(a => a.TryInsertAsync(It.IsAny<Alert>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_AtEnabledLimit_CreatesDisabled()
    {
        SetupHappyPath();
        _limits.Setup(l => l.CanEnableMoreAsync(_userId, It.IsAny<CancellationToken>())).ReturnsAsync(false);

        var result = await CreateHandler().Handle(ValidCommand(), CancellationToken.None);

        result.Outcome.Should().Be(CreateMetricAlertOutcome.Created);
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

        result.Outcome.Should().Be(CreateMetricAlertOutcome.DuplicateName);
        _alerts.Verify(a => a.TryInsertAsync(It.IsAny<Alert>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_DuplicateRule_ReturnsDuplicateRule()
    {
        SetupHappyPath();
        _alerts.Setup(a => a.MetricAlertExistsAsync(_userId, _stockId, It.IsAny<string>(),
                   It.IsAny<AlertOperator>(), It.IsAny<decimal>(), It.IsAny<AlertFrequency>(), It.IsAny<CancellationToken>()))
               .ReturnsAsync(true);

        var result = await CreateHandler().Handle(ValidCommand(), CancellationToken.None);

        result.Outcome.Should().Be(CreateMetricAlertOutcome.DuplicateRule);
        _alerts.Verify(a => a.TryInsertAsync(It.IsAny<Alert>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_LosesInsertRace_ReturnsConflict()
    {
        // Pre-checks pass, but a concurrent create won and the unique index rejected our insert.
        SetupHappyPath();
        _alerts.Setup(a => a.TryInsertAsync(It.IsAny<Alert>(), It.IsAny<CancellationToken>())).ReturnsAsync(false);

        var result = await CreateHandler().Handle(ValidCommand(), CancellationToken.None);

        // Re-check name is false (happy-path), so the lost race is attributed to the rule index → 409.
        result.Outcome.Should().Be(CreateMetricAlertOutcome.DuplicateRule);
    }
}
