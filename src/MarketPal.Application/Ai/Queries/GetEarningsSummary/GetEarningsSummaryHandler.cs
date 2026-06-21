using System.Text.Json;
using MarketPal.Application.Ai.Dtos;
using MarketPal.Application.Common;
using MarketPal.Application.Common.Interfaces;
using MediatR;

namespace MarketPal.Application.Ai.Queries.GetEarningsSummary;

public class GetEarningsSummaryHandler(
    IEarningsCalendarRepository earningsCalendarRepository,
    IAiSummaryRepository aiSummaryRepository)
    : IRequestHandler<GetEarningsSummaryQuery, EarningsSummaryContentDto?>
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<EarningsSummaryContentDto?> Handle(GetEarningsSummaryQuery request, CancellationToken ct)
    {
        // Resolve the id handle to the event's stable cache key.
        var earnings = await earningsCalendarRepository.GetByIdWithStockAsync(request.EarningsId, ct);
        if (earnings is null)
            return null;

        var targetKey = $"{earnings.StockId}:{earnings.Date:yyyy-MM-dd}";

        var summary = await aiSummaryRepository.FindAsync(AiSummaryTypes.Earnings, targetKey, ct);
        if (summary is null)
            return null;

        if (!await aiSummaryRepository.IsUnlockedAsync(request.UserId, summary.Id, ct))
            return null;

        return JsonSerializer.Deserialize<EarningsSummaryContentDto>(summary.Content, JsonOptions);
    }
}
