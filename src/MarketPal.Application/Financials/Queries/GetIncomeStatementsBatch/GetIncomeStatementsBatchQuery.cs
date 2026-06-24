using MarketPal.Application.Financials.Dtos;
using MediatR;

namespace MarketPal.Application.Financials.Queries.GetIncomeStatementsBatch;

/// <summary>
/// Income statements for many (ticker, fiscalYear, period) cells in one request — each with YoY growth
/// vs the prior year. <paramref name="Properties"/> (CSV) narrows the fields on every cell; default = all.
/// A single-stock "full report" is just a one-item batch.
/// </summary>
public record GetIncomeStatementsBatchQuery(IReadOnlyList<ReportPeriodRequest> Items, string[]? Properties = null)
    : IRequest<List<ReportItem<IncomeStatementDto>>>;
