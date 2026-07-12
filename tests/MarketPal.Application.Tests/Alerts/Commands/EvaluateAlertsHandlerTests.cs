using FluentAssertions;
using MarketPal.Application.Alerts;
using MarketPal.Application.Alerts.Commands.EvaluateAlerts;
using MarketPal.Application.Common.Interfaces;
using MarketPal.Domain.Alerts;
using Microsoft.Extensions.Logging;
using Moq;

namespace MarketPal.Application.Tests.Alerts.Commands;

public class EvaluateAlertsHandlerTests
{
    private readonly Mock<IAlertRepository> _alerts = new();
    private readonly Mock<IAlertSourceReader> _source = new();
    private readonly Mock<IAlertFireRepository> _fires = new();
    private readonly Mock<IAlertWatermarkRepository> _watermarks = new();
    private readonly Mock<IAlertEvalStateRepository> _evalStates = new();
    private readonly Guid _stockId = Guid.NewGuid();

    public EvaluateAlertsHandlerTests()
    {
        // Safe defaults so every awaited path is a no-op unless a test overrides it.
        _alerts.Setup(a => a.GetStockIdsWithEnabledAlertsAsync(It.IsAny<AlertType>(), It.IsAny<CancellationToken>()))
               .ReturnsAsync(new List<Guid>());
        _alerts.Setup(a => a.GetStockIdsWithEnabledReportAlertsAsync(It.IsAny<ReportEventType>(), It.IsAny<CancellationToken>()))
               .ReturnsAsync(new List<Guid>());
        _alerts.Setup(a => a.GetEnabledByStockAndTypeAsync(It.IsAny<Guid>(), It.IsAny<AlertType>(), It.IsAny<CancellationToken>()))
               .ReturnsAsync(new List<Alert>());
        _watermarks.Setup(w => w.GetAsync(It.IsAny<string>(), It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
                   .ReturnsAsync(new Dictionary<Guid, DateTime>());
        _watermarks.Setup(w => w.UpsertAsync(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
                   .Returns(Task.CompletedTask);
        _evalStates.Setup(s => s.GetByAlertIdsAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
                   .ReturnsAsync(new Dictionary<Guid, AlertEvalSnapshot>());
        _evalStates.Setup(s => s.UpsertAsync(It.IsAny<Guid>(), It.IsAny<bool?>(), It.IsAny<decimal?>(), It.IsAny<DateTime?>(), It.IsAny<CancellationToken>()))
                   .Returns(Task.CompletedTask);
        _fires.Setup(f => f.InsertPendingIgnoreDuplicatesAsync(It.IsAny<IReadOnlyList<AlertFire>>(), It.IsAny<CancellationToken>()))
              .ReturnsAsync((IReadOnlyList<AlertFire> list, CancellationToken _) => list.Count);
        _source.Setup(s => s.GetMetricMaxChangeAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
               .ReturnsAsync(new Dictionary<Guid, DateTime>());
        _source.Setup(s => s.ReadLatestMetricAsync(It.IsAny<string>(), It.IsAny<Guid>(), It.IsAny<bool>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
               .ReturnsAsync((LatestMetricValue?)null);
        _source.Setup(s => s.GetEarningsActualsSinceAsync(It.IsAny<Guid>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
               .ReturnsAsync(new List<EarningsActualEvent>());
        _source.Setup(s => s.GetInsiderTradesSinceAsync(It.IsAny<Guid>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
               .ReturnsAsync(new List<InsiderTradeEvent>());
    }

    private EvaluateAlertsHandler CreateHandler() =>
        new(_alerts.Object, _source.Object, _fires.Object, _watermarks.Object, _evalStates.Object,
            Mock.Of<ILogger<EvaluateAlertsHandler>>());

    /// <summary>Wires the metric pass to visit one stock with one metric alert.</summary>
    private Alert SetupMetricStock(
        decimal thresholdValue, AlertOperator op, LatestMetricValue? latest, bool? prevConditionMet,
        DateTime? watermark = null)
    {
        var alert = AlertTestFactory.MetricAlert(Guid.NewGuid(), AlertTestFactory.StockWith("AAPL", _stockId));
        alert.MetricName = "Revenue"; // → IncomeStatement source (real catalog)
        alert.Operator = op;
        alert.ThresholdValue = thresholdValue;
        alert.Frequency = AlertFrequency.Annual;

        _alerts.Setup(a => a.GetStockIdsWithEnabledAlertsAsync(AlertType.MetricThreshold, It.IsAny<CancellationToken>()))
               .ReturnsAsync(new List<Guid> { _stockId });
        _source.Setup(s => s.GetMetricMaxChangeAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
               .ReturnsAsync(new Dictionary<Guid, DateTime> { [_stockId] = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc) });
        if (watermark.HasValue)
            _watermarks.Setup(w => w.GetAsync(AlertDataTypes.Metric, It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
                       .ReturnsAsync(new Dictionary<Guid, DateTime> { [_stockId] = watermark.Value });
        _alerts.Setup(a => a.GetEnabledByStockAndTypeAsync(_stockId, AlertType.MetricThreshold, It.IsAny<CancellationToken>()))
               .ReturnsAsync(new List<Alert> { alert });
        if (prevConditionMet.HasValue)
            _evalStates.Setup(s => s.GetByAlertIdsAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
                       .ReturnsAsync(new Dictionary<Guid, AlertEvalSnapshot> { [alert.Id] = new AlertEvalSnapshot(prevConditionMet, null, null) });
        _source.Setup(s => s.ReadLatestMetricAsync("IncomeStatement", _stockId, true, "Revenue", It.IsAny<CancellationToken>()))
               .ReturnsAsync(latest);
        return alert;
    }

    [Fact]
    public async Task Handle_MetricConditionNewlyTrue_RecordsRisingEdgeFire()
    {
        var alert = SetupMetricStock(1_000_000_000m, AlertOperator.GreaterThan,
            new LatestMetricValue(2_000_000_000m, 2025, "FY"), prevConditionMet: null);

        await CreateHandler().Handle(new EvaluateAlertsCommand(), CancellationToken.None);

        _fires.Verify(f => f.InsertPendingIgnoreDuplicatesAsync(
            It.Is<IReadOnlyList<AlertFire>>(l => l.Count == 1
                && l[0].AlertId == alert.Id
                && l[0].EventKey == $"metric:{alert.Id}:2025:FY"
                && l[0].ObservedValue == 2_000_000_000m
                && l[0].ThresholdValueAtFire == 1_000_000_000m
                && l[0].FiredForPeriod == "FY-2025"), It.IsAny<CancellationToken>()), Times.Once);
        _evalStates.Verify(s => s.UpsertAsync(alert.Id, true, 2_000_000_000m, It.IsAny<DateTime?>(), It.IsAny<CancellationToken>()), Times.Once);
        _watermarks.Verify(w => w.UpsertAsync(_stockId, AlertDataTypes.Metric, It.IsAny<DateTime>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_MetricConditionStaysTrue_DoesNotRefire()
    {
        SetupMetricStock(1_000_000_000m, AlertOperator.GreaterThan,
            new LatestMetricValue(2_000_000_000m, 2025, "FY"), prevConditionMet: true);

        await CreateHandler().Handle(new EvaluateAlertsCommand(), CancellationToken.None);

        _fires.Verify(f => f.InsertPendingIgnoreDuplicatesAsync(It.IsAny<IReadOnlyList<AlertFire>>(), It.IsAny<CancellationToken>()), Times.Never);
        _watermarks.Verify(w => w.UpsertAsync(_stockId, AlertDataTypes.Metric, It.IsAny<DateTime>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_MetricConditionDropsFalse_ReArmsWithoutFiring()
    {
        var alert = SetupMetricStock(1_000_000_000m, AlertOperator.GreaterThan,
            new LatestMetricValue(500_000_000m, 2025, "FY"), prevConditionMet: true);

        await CreateHandler().Handle(new EvaluateAlertsCommand(), CancellationToken.None);

        _fires.Verify(f => f.InsertPendingIgnoreDuplicatesAsync(It.IsAny<IReadOnlyList<AlertFire>>(), It.IsAny<CancellationToken>()), Times.Never);
        _evalStates.Verify(s => s.UpsertAsync(alert.Id, false, 500_000_000m, It.IsAny<DateTime?>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData("LessThan", 50, true)]
    [InlineData("LessThan", 150, false)]
    [InlineData("EqualTo", 100, true)]
    [InlineData("GreaterThanOrEqual", 100, true)]
    [InlineData("LessThanOrEqual", 100, true)]
    public async Task Handle_OperatorSemantics_FireOnlyWhenSatisfied(string op, int value, bool expectFire)
    {
        // threshold fixed at 100; value varies
        SetupMetricStock(100m, Enum.Parse<AlertOperator>(op),
            new LatestMetricValue(value, 2025, "FY"), prevConditionMet: null);

        await CreateHandler().Handle(new EvaluateAlertsCommand(), CancellationToken.None);

        _fires.Verify(f => f.InsertPendingIgnoreDuplicatesAsync(It.IsAny<IReadOnlyList<AlertFire>>(), It.IsAny<CancellationToken>()),
            expectFire ? Times.Once() : Times.Never());
    }

    [Fact]
    public async Task Handle_NoSourceChangeSinceWatermark_SkipsStock()
    {
        var t = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        _alerts.Setup(a => a.GetStockIdsWithEnabledAlertsAsync(AlertType.MetricThreshold, It.IsAny<CancellationToken>()))
               .ReturnsAsync(new List<Guid> { _stockId });
        _source.Setup(s => s.GetMetricMaxChangeAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
               .ReturnsAsync(new Dictionary<Guid, DateTime> { [_stockId] = t });
        _watermarks.Setup(w => w.GetAsync(AlertDataTypes.Metric, It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
                   .ReturnsAsync(new Dictionary<Guid, DateTime> { [_stockId] = t }); // watermark == change → nothing new

        await CreateHandler().Handle(new EvaluateAlertsCommand(), CancellationToken.None);

        _alerts.Verify(a => a.GetEnabledByStockAndTypeAsync(It.IsAny<Guid>(), AlertType.MetricThreshold, It.IsAny<CancellationToken>()), Times.Never);
        _watermarks.Verify(w => w.UpsertAsync(It.IsAny<Guid>(), AlertDataTypes.Metric, It.IsAny<DateTime>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_RisingEdge_RecordsFireBeforeAdvancingWatermark()
    {
        SetupMetricStock(1_000_000_000m, AlertOperator.GreaterThan,
            new LatestMetricValue(2_000_000_000m, 2025, "FY"), prevConditionMet: null);

        var order = new List<string>();
        _fires.Setup(f => f.InsertPendingIgnoreDuplicatesAsync(It.IsAny<IReadOnlyList<AlertFire>>(), It.IsAny<CancellationToken>()))
              .Callback(() => order.Add("fire")).ReturnsAsync(1);
        _evalStates.Setup(s => s.UpsertAsync(It.IsAny<Guid>(), It.IsAny<bool?>(), It.IsAny<decimal?>(), It.IsAny<DateTime?>(), It.IsAny<CancellationToken>()))
                   .Callback(() => order.Add("state")).Returns(Task.CompletedTask);
        _watermarks.Setup(w => w.UpsertAsync(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
                   .Callback(() => order.Add("watermark")).Returns(Task.CompletedTask);

        await CreateHandler().Handle(new EvaluateAlertsCommand(), CancellationToken.None);

        // Crash-safety ordering: fire durably recorded before eval-state and before the watermark advances.
        order.Should().ContainInOrder("fire", "state", "watermark");
    }

    [Fact]
    public async Task Handle_SamePeriodReCross_ReusesPerPeriodKey_SoDbDedupSuppressesTheRefire()
    {
        // Intended: at most one fire per reporting period. After a re-arm (drop → re-cross) WITHIN the same
        // period the handler still builds a fire, but with the SAME per-(alert,period) EventKey as the first —
        // so the DB's UNIQUE (AlertId, EventKey) + ON CONFLICT DO NOTHING collapses it (no duplicate alert).
        var alert = SetupMetricStock(1_000_000_000m, AlertOperator.GreaterThan,
            new LatestMetricValue(2_000_000_000m, 2025, "FY"), prevConditionMet: false); // re-armed, same period

        await CreateHandler().Handle(new EvaluateAlertsCommand(), CancellationToken.None);

        _fires.Verify(f => f.InsertPendingIgnoreDuplicatesAsync(
            It.Is<IReadOnlyList<AlertFire>>(l => l.Count == 1 && l[0].EventKey == $"metric:{alert.Id}:2025:FY"),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_EarningsActualsLanded_RecordsOneShotFire()
    {
        var stock = AlertTestFactory.StockWith("AAPL", _stockId);
        var alert = AlertTestFactory.ReportAlert(Guid.NewGuid(), stock); // EventType = Earnings
        _alerts.Setup(a => a.GetStockIdsWithEnabledReportAlertsAsync(ReportEventType.Earnings, It.IsAny<CancellationToken>()))
               .ReturnsAsync(new List<Guid> { _stockId });
        _alerts.Setup(a => a.GetEnabledByStockAndTypeAsync(_stockId, AlertType.ReportEvent, It.IsAny<CancellationToken>()))
               .ReturnsAsync(new List<Alert> { alert });
        var at = new DateTime(2026, 2, 2, 0, 0, 0, DateTimeKind.Utc);
        _source.Setup(s => s.GetEarningsActualsSinceAsync(_stockId, It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
               .ReturnsAsync(new List<EarningsActualEvent> { new(new DateOnly(2026, 2, 1), at) });

        await CreateHandler().Handle(new EvaluateAlertsCommand(), CancellationToken.None);

        _fires.Verify(f => f.InsertPendingIgnoreDuplicatesAsync(
            It.Is<IReadOnlyList<AlertFire>>(l => l.Count == 1
                && l[0].AlertId == alert.Id
                && l[0].EventKey == $"earnings:{_stockId}:2026-02-01"), It.IsAny<CancellationToken>()), Times.Once);
        _watermarks.Verify(w => w.UpsertAsync(_stockId, AlertDataTypes.Earnings, at, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_NewInsiderTrade_RecordsFireKeyedByTradeId()
    {
        var stock = AlertTestFactory.StockWith("AAPL", _stockId);
        var alert = AlertTestFactory.ReportAlert(Guid.NewGuid(), stock);
        alert.EventType = ReportEventType.Insider;
        var tradeId = Guid.NewGuid();
        _alerts.Setup(a => a.GetStockIdsWithEnabledReportAlertsAsync(ReportEventType.Insider, It.IsAny<CancellationToken>()))
               .ReturnsAsync(new List<Guid> { _stockId });
        _alerts.Setup(a => a.GetEnabledByStockAndTypeAsync(_stockId, AlertType.ReportEvent, It.IsAny<CancellationToken>()))
               .ReturnsAsync(new List<Alert> { alert });
        _source.Setup(s => s.GetInsiderTradesSinceAsync(_stockId, It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
               .ReturnsAsync(new List<InsiderTradeEvent> { new(tradeId, new DateTime(2026, 3, 1, 0, 0, 0, DateTimeKind.Utc)) });

        await CreateHandler().Handle(new EvaluateAlertsCommand(), CancellationToken.None);

        _fires.Verify(f => f.InsertPendingIgnoreDuplicatesAsync(
            It.Is<IReadOnlyList<AlertFire>>(l => l.Count == 1 && l[0].EventKey == $"insider:{tradeId}"),
            It.IsAny<CancellationToken>()), Times.Once);
    }
}
