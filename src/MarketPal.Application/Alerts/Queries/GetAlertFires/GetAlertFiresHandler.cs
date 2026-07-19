using MarketPal.Application.Alerts.Dtos;
using MarketPal.Application.Common.Interfaces;
using MediatR;

namespace MarketPal.Application.Alerts.Queries.GetAlertFires;

public class GetAlertFiresHandler(IAlertFireRepository fireRepository)
    : IRequestHandler<GetAlertFiresQuery, GetAlertFiresResult>
{
    public async Task<GetAlertFiresResult> Handle(GetAlertFiresQuery request, CancellationToken ct)
    {
        var (items, total) = await fireRepository.GetByUserIdPagedAsync(
            request.UserId, request.Skip, request.Take, ct);

        var dtos = items.Select(f => new AlertFireDto(
            f.Id,
            f.AlertId,
            f.Alert.Name,
            f.Alert.Stock.Ticker,
            f.Alert.Type.ToString(),
            f.Alert.MetricName,
            f.Alert.EventType?.ToString(),
            f.ObservedValue,
            f.ThresholdValueAtFire,
            f.FiredForPeriod,
            f.Status.ToString(),
            f.LastError,
            f.TriggeredAt)).ToList();

        return new GetAlertFiresResult(total, dtos);
    }
}
