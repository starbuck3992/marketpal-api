using MediatR;

namespace MarketPal.Application.Reports.Queries.GetReport;

public record GetReportQuery(Guid UserId, Guid ReportId) : IRequest<GetReportResult>;

public record GetReportResult(bool Found, string? Type, object? Content);
