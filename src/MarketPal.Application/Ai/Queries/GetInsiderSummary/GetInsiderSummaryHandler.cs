using System.Text.Json;
using MarketPal.Application.Ai.Dtos;
using MarketPal.Application.Common;
using MarketPal.Application.Common.Interfaces;
using MediatR;

namespace MarketPal.Application.Ai.Queries.GetInsiderSummary;

public class GetInsiderSummaryHandler(
    IInsiderTradeRepository insiderTradeRepository,
    IAiSummaryRepository aiSummaryRepository)
    : IRequestHandler<GetInsiderSummaryQuery, InsiderSummaryContentDto?>
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<InsiderSummaryContentDto?> Handle(GetInsiderSummaryQuery request, CancellationToken ct)
    {
        // Resolve the id handle to the activity's stable cache key (stockId, transactionDate).
        var anchor = await insiderTradeRepository.GetByIdWithStockAsync(request.InsiderTradeId, ct);
        if (anchor is null)
            return null;

        var targetKey = $"{anchor.StockId}:{anchor.TransactionDate:yyyy-MM-dd}";

        var summary = await aiSummaryRepository.FindAsync(AiSummaryTypes.Insider, targetKey, ct);
        if (summary is null)
            return null;

        if (!await aiSummaryRepository.IsUnlockedAsync(request.UserId, summary.Id, ct))
            return null;

        return JsonSerializer.Deserialize<InsiderSummaryContentDto>(summary.Content, JsonOptions);
    }
}
