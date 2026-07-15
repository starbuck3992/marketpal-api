using MarketPal.Application.Alerts.Dtos;
using MediatR;

namespace MarketPal.Application.Alerts.Queries.GetAlertFires;

public record GetAlertFiresQuery(Guid UserId, int Skip, int Take) : IRequest<GetAlertFiresResult>;

public record GetAlertFiresResult(int TotalCount, List<AlertFireDto> Items);
