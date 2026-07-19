using MediatR;

namespace MarketPal.Application.Alerts.Commands.CreateMetricAlert;

public record CreateMetricAlertCommand(
    Guid UserId,
    string Ticker,
    string MetricName,
    string Operator,
    decimal ThresholdValue,
    string Frequency,
    List<string>? DeliveryChannels,
    string? Name) : IRequest<CreateMetricAlertResult>;

public enum CreateMetricAlertOutcome
{
    Created,
    InvalidInput,
    ChannelNotLinked,
    DuplicateName,
    DuplicateRule,
    LimitReached
}

public record CreateMetricAlertResult(
    CreateMetricAlertOutcome Outcome, Guid? AlertId = null, string? Error = null, bool CreatedDisabled = false);
