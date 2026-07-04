namespace MarketPal.Application.Alerts.Dtos;

/// <summary>
/// Unified view of an alert (either kind). <see cref="Type"/> tells the FE which set of
/// fields is populated: MetricThreshold → MetricName/Operator/ThresholdValue/Frequency;
/// ReportEvent → EventType. Code fields (Type/Operator/Frequency/EventType) are the enum
/// names — the FE keys on these literals.
/// </summary>
public record AlertDto(
    Guid Id,
    string Type,
    string Ticker,
    string Name,
    bool IsEnabled,
    List<string> DeliveryChannels,
    string? MetricName,
    string? Operator,
    decimal? ThresholdValue,
    string? Frequency,
    string? EventType,
    DateTime CreatedAt);
