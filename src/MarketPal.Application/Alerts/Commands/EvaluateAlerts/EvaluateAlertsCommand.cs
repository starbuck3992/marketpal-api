using MediatR;

namespace MarketPal.Application.Alerts.Commands.EvaluateAlerts;

/// <summary>
/// The alert evaluation engine (Card 2). Watermark-driven pull: for each alert-relevant stock whose
/// source data changed since it was last evaluated, evaluate its alerts and record Pending fires for
/// Card 3 to deliver. Fire-and-forget — the Worker discards the (void) result and logs its own summary.
/// </summary>
public record EvaluateAlertsCommand : IRequest;
