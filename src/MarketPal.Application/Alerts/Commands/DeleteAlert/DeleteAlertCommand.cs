using MediatR;

namespace MarketPal.Application.Alerts.Commands.DeleteAlert;

public record DeleteAlertCommand(Guid UserId, Guid AlertId) : IRequest<DeleteAlertResult>;

public record DeleteAlertResult(bool Deleted);
