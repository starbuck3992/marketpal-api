using MarketPal.Application.Financials.Dtos;
using MediatR;

namespace MarketPal.Application.Financials.Queries.GetKeyMetricsBatch;

/// <summary>
/// Key metrics for many (ticker, fiscalYear, period) cells in one request — each with YoY growth vs the
/// prior year. <paramref name="Properties"/> (CSV) narrows the fields on every cell; default = all.
/// (Each cell's underlying range query imports from FMP on demand, like the batch endpoint.)
/// </summary>
public record GetKeyMetricsBatchQuery(IReadOnlyList<ReportPeriodRequest> Items, string[]? Properties = null)
    : IRequest<List<ReportItem<KeyMetricsDto>>>;
