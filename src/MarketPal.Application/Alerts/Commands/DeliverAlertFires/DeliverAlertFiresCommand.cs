using MediatR;

namespace MarketPal.Application.Alerts.Commands.DeliverAlertFires;

/// <summary>
/// The delivery drain (Card 3): sends due Pending alert_fires to the user's chosen channels
/// (email / Discord DM) and transitions each fire to Sent, a backoff retry, or Failed.
/// Run by the Worker (job "deliver-alert-fires") — never on a request path.
/// </summary>
public record DeliverAlertFiresCommand : IRequest<DeliverAlertFiresResult>;

public record DeliverAlertFiresResult(int Sent, int Retried, int Failed);
