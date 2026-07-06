using MarketPal.Application.Common.Interfaces;
using MarketPal.Domain.Alerts;
using MediatR;
using Microsoft.Extensions.Logging;

namespace MarketPal.Application.Alerts.Commands.EvaluateAlerts;

/// <summary>
/// Watermark-driven pull evaluator. Three passes (metric / earnings / insider); each processes only the
/// alert-relevant stocks whose source data changed since their per-(stock, dataType) watermark, records
/// Pending fires, then advances the watermark.
///
/// Correctness rests on two things, NOT on a single big transaction:
///  • Content-addressed EventKey + INSERT … ON CONFLICT DO NOTHING → an alert never fires twice per event.
///  • Ordering per stock: record fires FIRST, then transition state, then the watermark. A crash between
///    steps only ever causes a redundant re-fire that the ON CONFLICT collapses — never a lost or double alert.
/// All reads are AsNoTracking and all writes are raw upserts, so the change tracker stays empty (no OOM).
/// </summary>
public class EvaluateAlertsHandler(
    IAlertRepository alertRepository,
    IAlertSourceReader sourceReader,
    IAlertFireRepository fireRepository,
    IAlertWatermarkRepository watermarkRepository,
    IAlertEvalStateRepository evalStateRepository,
    ILogger<EvaluateAlertsHandler> logger)
    : IRequestHandler<EvaluateAlertsCommand>
{
    public async Task Handle(EvaluateAlertsCommand request, CancellationToken ct)
    {
        var metric = await EvaluateMetricAlertsAsync(ct);
        var earnings = await EvaluateEarningsAlertsAsync(ct);
        var insider = await EvaluateInsiderAlertsAsync(ct);

        logger.LogInformation(
            "Alert evaluation complete — fires recorded: {Metric} metric, {Earnings} earnings, {Insider} insider.",
            metric, earnings, insider);
    }

    // ── Pass A: metric-threshold alerts (rising edge) ─────────────────────────────────────────
    private async Task<int> EvaluateMetricAlertsAsync(CancellationToken ct)
    {
        var stockIds = await alertRepository.GetStockIdsWithEnabledAlertsAsync(AlertType.MetricThreshold, ct);
        if (stockIds.Count == 0) return 0;

        var watermarks = await watermarkRepository.GetAsync(AlertDataTypes.Metric, stockIds, ct);
        var maxChange = await sourceReader.GetMetricMaxChangeAsync(stockIds, ct);

        var fired = 0;
        foreach (var stockId in stockIds)
        {
            // No source data yet, or nothing changed since we last evaluated this stock.
            if (!maxChange.TryGetValue(stockId, out var change)) continue;
            var watermark = watermarks.GetValueOrDefault(stockId, DateTime.MinValue);
            if (change <= watermark) continue;

            var alerts = await alertRepository.GetEnabledByStockAndTypeAsync(stockId, AlertType.MetricThreshold, ct);
            if (alerts.Count > 0)
            {
                var prior = await evalStateRepository.GetByAlertIdsAsync(alerts.Select(a => a.Id).ToList(), ct);
                var now = DateTime.UtcNow;
                var fires = new List<AlertFire>();
                var stateUpdates = new List<(Guid AlertId, bool ConditionMet, decimal? Value, DateTime? FiredAt)>();

                foreach (var alert in alerts)
                {
                    var source = AlertMetricCatalog.GetSourceForMetric(alert.MetricName);
                    if (source is null || alert.MetricName is null || alert.Operator is null
                        || alert.Frequency is null || alert.ThresholdValue is null)
                        continue; // malformed metric alert — skip defensively

                    var latest = await sourceReader.ReadLatestMetricAsync(
                        source, stockId, alert.Frequency == AlertFrequency.Annual, alert.MetricName, ct);

                    var value = latest?.Value;
                    var conditionMet = value.HasValue && Compare(value.Value, alert.Operator.Value, alert.ThresholdValue.Value);

                    var wasMet = prior.GetValueOrDefault(alert.Id)?.LastConditionMet;
                    var risingEdge = conditionMet && wasMet != true;

                    // A metric alert fires AT MOST ONCE per reporting period: the EventKey is per
                    // (alert, FiscalYear, Period). A genuine NEW-period crossing has a distinct key and fires.
                    // A same-period restatement wobble (cross→drop→re-cross within one period) re-arms and
                    // rebuilds the fire here, but the identical EventKey is collapsed by the DB's ON CONFLICT
                    // (deliberate — a restatement oscillation is noise, not a new signal).
                    if (risingEdge)
                        fires.Add(new AlertFire
                        {
                            Id = Guid.NewGuid(),
                            AlertId = alert.Id,
                            UserId = alert.UserId,
                            EventKey = $"metric:{alert.Id}:{latest!.FiscalYear}:{latest.Period}",
                            Status = AlertFireStatus.Pending,
                            ObservedValue = value,
                            ThresholdValueAtFire = alert.ThresholdValue,
                            FiredForPeriod = $"{latest.Period}-{latest.FiscalYear}",
                            DeliveryChannelsSnapshot = alert.DeliveryChannels,
                            TriggeredAt = now,
                            CreatedAt = now,
                            UpdatedAt = now
                        });

                    stateUpdates.Add((alert.Id, conditionMet, value,
                        risingEdge ? now : prior.GetValueOrDefault(alert.Id)?.LastFiredAt));
                }

                // 1) fires FIRST, 2) transition state, 3) watermark last — see the class remarks.
                if (fires.Count > 0)
                    fired += await fireRepository.InsertPendingIgnoreDuplicatesAsync(fires, ct);

                foreach (var s in stateUpdates)
                    await evalStateRepository.UpsertAsync(s.AlertId, s.ConditionMet, s.Value, s.FiredAt, ct);
            }

            await watermarkRepository.UpsertAsync(stockId, AlertDataTypes.Metric, change, ct);
        }

        return fired;
    }

    // ── Pass B: earnings-actuals report alerts (one-shot per event) ───────────────────────────
    private async Task<int> EvaluateEarningsAlertsAsync(CancellationToken ct)
    {
        var stockIds = await alertRepository.GetStockIdsWithEnabledReportAlertsAsync(ReportEventType.Earnings, ct);
        if (stockIds.Count == 0) return 0;

        var watermarks = await watermarkRepository.GetAsync(AlertDataTypes.Earnings, stockIds, ct);

        var fired = 0;
        foreach (var stockId in stockIds)
        {
            var watermark = watermarks.GetValueOrDefault(stockId, DateTime.MinValue);
            var events = await sourceReader.GetEarningsActualsSinceAsync(stockId, watermark, ct);
            if (events.Count == 0) continue;

            var alerts = (await alertRepository.GetEnabledByStockAndTypeAsync(stockId, AlertType.ReportEvent, ct))
                .Where(a => a.EventType == ReportEventType.Earnings)
                .ToList();

            var now = DateTime.UtcNow;
            var maxAt = watermark;
            var fires = new List<AlertFire>();
            foreach (var ev in events)
            {
                if (ev.ActualsLandedAt > maxAt) maxAt = ev.ActualsLandedAt;
                foreach (var alert in alerts)
                    fires.Add(new AlertFire
                    {
                        Id = Guid.NewGuid(),
                        AlertId = alert.Id,
                        UserId = alert.UserId,
                        EventKey = $"earnings:{stockId}:{ev.Date:yyyy-MM-dd}",
                        Status = AlertFireStatus.Pending,
                        FiredForPeriod = ev.Date.ToString("yyyy-MM-dd"),
                        DeliveryChannelsSnapshot = alert.DeliveryChannels,
                        TriggeredAt = now,
                        CreatedAt = now,
                        UpdatedAt = now
                    });
            }

            if (fires.Count > 0)
                fired += await fireRepository.InsertPendingIgnoreDuplicatesAsync(fires, ct);

            await watermarkRepository.UpsertAsync(stockId, AlertDataTypes.Earnings, maxAt, ct);
        }

        return fired;
    }

    // ── Pass C: insider report alerts (one-shot per new trade) ────────────────────────────────
    private async Task<int> EvaluateInsiderAlertsAsync(CancellationToken ct)
    {
        var stockIds = await alertRepository.GetStockIdsWithEnabledReportAlertsAsync(ReportEventType.Insider, ct);
        if (stockIds.Count == 0) return 0;

        var watermarks = await watermarkRepository.GetAsync(AlertDataTypes.Insider, stockIds, ct);

        var fired = 0;
        foreach (var stockId in stockIds)
        {
            var watermark = watermarks.GetValueOrDefault(stockId, DateTime.MinValue);
            var events = await sourceReader.GetInsiderTradesSinceAsync(stockId, watermark, ct);
            if (events.Count == 0) continue;

            var alerts = (await alertRepository.GetEnabledByStockAndTypeAsync(stockId, AlertType.ReportEvent, ct))
                .Where(a => a.EventType == ReportEventType.Insider)
                .ToList();

            var now = DateTime.UtcNow;
            var maxAt = watermark;
            var fires = new List<AlertFire>();
            foreach (var ev in events)
            {
                if (ev.CreatedAt > maxAt) maxAt = ev.CreatedAt;
                foreach (var alert in alerts)
                    fires.Add(new AlertFire
                    {
                        Id = Guid.NewGuid(),
                        AlertId = alert.Id,
                        UserId = alert.UserId,
                        EventKey = $"insider:{ev.TradeId}",
                        Status = AlertFireStatus.Pending,
                        DeliveryChannelsSnapshot = alert.DeliveryChannels,
                        TriggeredAt = now,
                        CreatedAt = now,
                        UpdatedAt = now
                    });
            }

            if (fires.Count > 0)
                fired += await fireRepository.InsertPendingIgnoreDuplicatesAsync(fires, ct);

            await watermarkRepository.UpsertAsync(stockId, AlertDataTypes.Insider, maxAt, ct);
        }

        return fired;
    }

    private static bool Compare(decimal value, AlertOperator op, decimal threshold) => op switch
    {
        AlertOperator.GreaterThan => value > threshold,
        AlertOperator.LessThan => value < threshold,
        AlertOperator.GreaterThanOrEqual => value >= threshold,
        AlertOperator.LessThanOrEqual => value <= threshold,
        AlertOperator.EqualTo => value == threshold,
        _ => false
    };
}
