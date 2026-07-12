using MarketPal.Application.Alerts.Dtos;
using MarketPal.Application.Common.Interfaces;
using MediatR;

namespace MarketPal.Application.Alerts.Queries.GetAlerts;

public class GetAlertsHandler(IAlertRepository alertRepository)
    : IRequestHandler<GetAlertsQuery, List<AlertDto>>
{
    public async Task<List<AlertDto>> Handle(GetAlertsQuery request, CancellationToken ct)
    {
        var alerts = await alertRepository.GetByUserIdAsync(request.UserId, ct);
        return alerts.Select(AlertMapper.ToDto).ToList();
    }
}
