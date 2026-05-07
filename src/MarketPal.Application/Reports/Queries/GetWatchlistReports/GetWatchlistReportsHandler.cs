using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Reports.Dtos;
using MediatR;

namespace MarketPal.Application.Reports.Queries.GetWatchlistReports;

public class GetWatchlistReportsHandler(IReportRepository reportRepository)
    : IRequestHandler<GetWatchlistReportsQuery, List<ReportSummaryDto>>
{
    public async Task<List<ReportSummaryDto>> Handle(GetWatchlistReportsQuery request, CancellationToken ct)
    {
        var reports = await reportRepository.GetByWatchlistIdForUserAsync(
            request.WatchlistId, request.UserId, ct);

        return reports.Select(r => new ReportSummaryDto(
            Id: r.Id,
            Type: r.Type,
            WatchlistId: r.WatchlistId,
            PeriodStart: r.PeriodStart,
            PeriodEnd: r.PeriodEnd,
            CreatedAt: r.CreatedAt
        )).ToList();
    }
}
