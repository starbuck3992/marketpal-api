using MarketPal.Application.Ai.Dtos;
using MarketPal.Application.Common;
using MarketPal.Application.Common.Interfaces;
using MarketPal.Domain.Auth;
using MediatR;

namespace MarketPal.Application.Ai.Queries.GetInsiderSummary;

public class GetInsiderSummaryHandler(
    IInsiderTradeRepository insiderTradeRepository,
    IAiSummaryRepository aiSummaryRepository,
    IUserRepository userRepository,
    ISummaryLocalizer localizer)
    : IRequestHandler<GetInsiderSummaryQuery, InsiderSummaryContentDto?>
{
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

        var language = await userRepository.GetLanguageAsync(request.UserId, ct) ?? UserLanguages.Default;
        return await localizer.LocalizeAsync<InsiderSummaryContentDto>(summary, language, ct);
    }
}
