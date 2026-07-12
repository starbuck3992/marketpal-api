using MarketPal.Application.Alerts.Dtos;
using MediatR;

namespace MarketPal.Application.Alerts.Queries.GetAlertMetricCatalog;

public class GetAlertMetricCatalogHandler
    : IRequestHandler<GetAlertMetricCatalogQuery, List<AlertMetricGroup>>
{
    public Task<List<AlertMetricGroup>> Handle(GetAlertMetricCatalogQuery request, CancellationToken ct)
        => Task.FromResult(AlertMetricCatalog.GetGroups().ToList());
}
