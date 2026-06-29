using MarketPal.Application.Ai.Dtos;
using MediatR;

namespace MarketPal.Application.Ai.Commands.GetOrGenerateInsiderSummary;

public record GetOrGenerateInsiderSummaryCommand(Guid UserId, Guid InsiderTradeId)
    : IRequest<GetOrGenerateInsiderSummaryResult>;

public enum GetOrGenerateInsiderSummaryOutcome
{
    Generated,          // first request across all users — AI ran, summary cached + unlocked, tokens charged
    Unlocked,           // cache hit, user unlocked it now — tokens charged, no AI call
    AlreadyUnlocked,    // user had already unlocked it — free
    NotFound,           // no such insider trade
    InsufficientTokens
}

public record GetOrGenerateInsiderSummaryResult(
    GetOrGenerateInsiderSummaryOutcome Outcome,
    InsiderSummaryContentDto? Summary = null,
    int? CurrentBalance = null,
    int? RequiredAmount = null);
