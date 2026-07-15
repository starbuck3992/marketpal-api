using MarketPal.Application.Alerts.Dtos;
using MarketPal.Domain.Alerts;

namespace MarketPal.Application.Alerts;

/// <summary>Maps an <see cref="Alert"/> (with its Stock loaded) to the API <see cref="AlertDto"/>.</summary>
public static class AlertMapper
{
    public static AlertDto ToDto(Alert alert) => new(
        alert.Id,
        alert.Type.ToString(),
        alert.Stock.Ticker,
        alert.Name,
        alert.IsEnabled,
        alert.DeliveryChannels.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList(),
        alert.MetricName,
        alert.Operator?.ToString(),
        alert.ThresholdValue,
        alert.Frequency?.ToString(),
        alert.EventType?.ToString(),
        alert.Type == AlertType.ReportEvent ? alert.GenerateAiSummary : null,
        alert.CreatedAt);
}
