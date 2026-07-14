using MarketPal.Application.Ai.Dtos;
using MarketPal.Domain.Financials;

namespace MarketPal.Application.Ai;

/// <summary>
/// The AI generation core for earnings summaries — gathers context (news, press releases, price
/// reaction) and calls Claude. Deliberately knows nothing about tokens, unlocks, or caching: the paid
/// endpoint (GetOrGenerateEarningsSummary) and system callers (alert delivery) wrap it with their own
/// charging/persistence rules. <paramref name="earnings"/> must have its Stock loaded.
/// </summary>
public interface IEarningsSummaryGenerator
{
    Task<EarningsSummaryContentDto> GenerateAsync(EarningsCalendar earnings, CancellationToken ct = default);
}
