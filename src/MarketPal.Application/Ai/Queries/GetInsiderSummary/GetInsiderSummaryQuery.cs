using MarketPal.Application.Ai.Dtos;
using MediatR;

namespace MarketPal.Application.Ai.Queries.GetInsiderSummary;

/// <summary>
/// Free read of an insider-activity summary the user has already unlocked. Returns null if the
/// insider trade/summary doesn't exist or the user hasn't unlocked it (FE then shows the unlock
/// CTA → POST).
/// </summary>
public record GetInsiderSummaryQuery(Guid UserId, Guid InsiderTradeId)
    : IRequest<InsiderSummaryContentDto?>;
