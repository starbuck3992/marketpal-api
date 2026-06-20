using MarketPal.Application.Ai.Dtos;
using MediatR;

namespace MarketPal.Application.Ai.Commands.GetOrGenerateEarningsSummary;

public record GetOrGenerateEarningsSummaryCommand(Guid UserId, Guid StockId, DateOnly Date)
    : IRequest<GetOrGenerateEarningsSummaryResult>;

public enum GetOrGenerateEarningsSummaryOutcome
{
    Generated,          // first request across all users — AI ran, summary cached + unlocked, tokens charged
    Unlocked,           // cache hit, user unlocked it now — tokens charged, no AI call
    AlreadyUnlocked,    // user had already unlocked it — free
    NotFound,           // no such earnings event
    InsufficientTokens
}

public record GetOrGenerateEarningsSummaryResult(
    GetOrGenerateEarningsSummaryOutcome Outcome,
    EarningsSummaryContentDto? Summary = null,
    int? CurrentBalance = null,
    int? RequiredAmount = null);
