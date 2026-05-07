using MarketPal.Application.Reports.Dtos;
using MediatR;

namespace MarketPal.Application.Reports.Queries.GetWatchlistReports;

public record GetWatchlistReportsQuery(Guid UserId, Guid WatchlistId)
    : IRequest<List<ReportSummaryDto>>;
