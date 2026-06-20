using MarketPal.Application.Ai.Dtos;
using MediatR;

namespace MarketPal.Application.Ai.Queries.GetEarningsSummary;

/// <summary>
/// Free read of an earnings summary the user has already unlocked. Returns null if the summary
/// doesn't exist or the user hasn't unlocked it (FE then shows the unlock CTA → POST to generate).
/// </summary>
public record GetEarningsSummaryQuery(Guid UserId, Guid StockId, DateOnly Date)
    : IRequest<EarningsSummaryContentDto?>;
