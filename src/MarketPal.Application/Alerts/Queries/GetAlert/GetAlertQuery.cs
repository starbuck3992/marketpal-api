using MarketPal.Application.Alerts.Dtos;
using MediatR;

namespace MarketPal.Application.Alerts.Queries.GetAlert;

public record GetAlertQuery(Guid UserId, Guid AlertId) : IRequest<AlertDto?>;
