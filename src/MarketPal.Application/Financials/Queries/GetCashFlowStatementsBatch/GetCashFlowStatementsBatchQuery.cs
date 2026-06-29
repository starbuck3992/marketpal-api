using MarketPal.Application.Financials.Dtos;
using MediatR;

namespace MarketPal.Application.Financials.Queries.GetCashFlowStatementsBatch;

/// <summary>
/// Cash-flow statements for many (ticker, fiscalYear, period) cells in one request — each with YoY growth
/// vs the prior year. <paramref name="Properties"/> (CSV) narrows the fields on every cell; default = all.
/// </summary>
public record GetCashFlowStatementsBatchQuery(IReadOnlyList<ReportPeriodRequest> Items, string[]? Properties = null)
    : IRequest<List<ReportItem<CashFlowStatementDto>>>;
