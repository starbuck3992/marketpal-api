using MarketPal.Application.Alerts.Dtos;
using MediatR;

namespace MarketPal.Application.Alerts.Queries.GetAlerts;

public record GetAlertsQuery(Guid UserId) : IRequest<List<AlertDto>>;
