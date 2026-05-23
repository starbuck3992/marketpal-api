using System.Text.Json;
using MarketPal.Application.Common.Interfaces;
using MarketPal.Application.Reports.Dtos;
using MediatR;

namespace MarketPal.Application.Reports.Queries.GetReport;

public class GetReportHandler(IReportRepository reportRepository)
    : IRequestHandler<GetReportQuery, GetReportResult>
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<GetReportResult> Handle(GetReportQuery request, CancellationToken ct)
    {
        var report = await reportRepository.GetByIdForUserAsync(request.ReportId, request.UserId, ct);
        if (report is null)
            return new GetReportResult(false, null, null);

        // Type-aware deserialization. New report types add a case here.
        object? content = report.Type switch
        {
            ReportTypes.WatchlistWeekly => JsonSerializer.Deserialize<WatchlistWeeklyReportDto>(report.Content, JsonOptions),
            _ => null
        };

        return new GetReportResult(true, report.Type, content);
    }
}
