using MediatR;

namespace MarketPal.Application.Alerts.Commands.CreateReportAlert;

public record CreateReportAlertCommand(
    Guid UserId,
    string Ticker,
    string EventType,
    List<string>? DeliveryChannels,
    string? Name,
    bool GenerateAiSummary = true) : IRequest<CreateReportAlertResult>;

public enum CreateReportAlertOutcome
{
    Created,
    InvalidInput,
    ChannelNotLinked,
    DuplicateName,
    DuplicateRule,
    LimitReached
}

public record CreateReportAlertResult(
    CreateReportAlertOutcome Outcome, Guid? AlertId = null, string? Error = null, bool CreatedDisabled = false);
