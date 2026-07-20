using MarketPal.Application.Alerts.Dtos;
using MediatR;

namespace MarketPal.Application.Alerts.Commands.UpdateAlert;

/// <summary>
/// Partial update of an alert's editable fields — only non-null fields are applied.
/// The rule itself (stock, metric/operator/threshold/frequency or event type) is immutable;
/// delete and recreate to change it.
/// </summary>
public record UpdateAlertCommand(
    Guid UserId,
    Guid AlertId,
    string? Name,
    bool? IsEnabled,
    List<string>? DeliveryChannels,
    bool? GenerateAiSummary = null) : IRequest<UpdateAlertResult>;

public enum UpdateAlertOutcome
{
    Updated,
    NotFound,
    InvalidInput,
    ChannelNotLinked,
    DuplicateName,
    EnabledLimitReached
}

public record UpdateAlertResult(UpdateAlertOutcome Outcome, AlertDto? Alert = null, string? Error = null);
