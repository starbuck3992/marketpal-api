using FluentAssertions;
using MarketPal.Application.Alerts.Commands.DeleteAlert;
using MarketPal.Application.Common.Interfaces;
using Moq;

namespace MarketPal.Application.Tests.Alerts.Commands;

public class DeleteAlertHandlerTests
{
    private readonly Mock<IAlertRepository> _alerts = new();
    private readonly Guid _userId = Guid.NewGuid();

    private DeleteAlertHandler CreateHandler() => new(_alerts.Object);

    [Fact]
    public async Task Handle_RowDeleted_ReturnsTrue()
    {
        var alertId = Guid.NewGuid();
        _alerts.Setup(a => a.DeleteForUserAsync(alertId, _userId, It.IsAny<CancellationToken>())).ReturnsAsync(1);

        var result = await CreateHandler().Handle(new DeleteAlertCommand(_userId, alertId), CancellationToken.None);

        result.Deleted.Should().BeTrue();
    }

    [Fact]
    public async Task Handle_NothingDeleted_ReturnsFalse()
    {
        _alerts.Setup(a => a.DeleteForUserAsync(It.IsAny<Guid>(), _userId, It.IsAny<CancellationToken>())).ReturnsAsync(0);

        var result = await CreateHandler().Handle(new DeleteAlertCommand(_userId, Guid.NewGuid()), CancellationToken.None);

        result.Deleted.Should().BeFalse();
    }
}
