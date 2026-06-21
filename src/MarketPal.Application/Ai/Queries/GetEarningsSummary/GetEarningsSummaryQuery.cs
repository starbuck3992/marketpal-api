using MarketPal.Application.Ai.Dtos;
using MediatR;

namespace MarketPal.Application.Ai.Queries.GetEarningsSummary;

/// <summary>
/// Free read of an earnings summary the user has already unlocked. Returns null if the earnings
/// event/summary doesn't exist or the user hasn't unlocked it (FE then shows the unlock CTA → POST).
/// </summary>
public record GetEarningsSummaryQuery(Guid UserId, Guid EarningsId)
    : IRequest<EarningsSummaryContentDto?>;
