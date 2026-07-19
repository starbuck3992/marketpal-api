namespace MarketPal.Application.Alerts.Dtos;

/// <summary>
/// One entry in the user's notification history (a fired alert). Code fields (`Type`, `EventType`,
/// `Status`) are enum names the FE keys on: Type = MetricThreshold|ReportEvent; Status =
/// Pending|Sent|Failed. Metric fields are null for report-event fires and vice versa.
/// `LastError` carries the failure reason (e.g. "Discord not connected") when Status is Failed, else null.
/// </summary>
public record AlertFireDto(
    Guid Id,
    Guid AlertId,
    string AlertName,
    string Ticker,
    string Type,
    string? MetricName,
    string? EventType,
    decimal? ObservedValue,
    decimal? ThresholdValueAtFire,
    string? FiredForPeriod,
    string Status,
    string? LastError,
    DateTime TriggeredAt);
