using MarketPal.Application.Alerts.Dtos;
using MediatR;

namespace MarketPal.Application.Alerts.Queries.GetAlertMetricCatalog;

public record GetAlertMetricCatalogQuery() : IRequest<List<AlertMetricGroup>>;
