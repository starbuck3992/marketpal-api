using MarketPal.Application.Alerts.Dtos;
using MarketPal.Application.Common.Interfaces;
using MediatR;

namespace MarketPal.Application.Alerts.Queries.GetAlert;

public class GetAlertHandler(IAlertRepository alertRepository)
    : IRequestHandler<GetAlertQuery, AlertDto?>
{
    public async Task<AlertDto?> Handle(GetAlertQuery request, CancellationToken ct)
    {
        var alert = await alertRepository.GetByIdForUserAsync(request.AlertId, request.UserId, track: false, ct);
        return alert is null ? null : AlertMapper.ToDto(alert);
    }
}
