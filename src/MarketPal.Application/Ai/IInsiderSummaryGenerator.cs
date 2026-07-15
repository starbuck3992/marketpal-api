using MarketPal.Application.Ai.Dtos;
using MarketPal.Domain.Financials;

namespace MarketPal.Application.Ai;

/// <summary>
/// The AI generation core for insider-activity summaries — gathers the stock's 90-day windowed insider
/// activity up to (and including) the anchor trade's transaction date and calls Claude. Deliberately
/// knows nothing about tokens, unlocks, or caching: the paid endpoint (GetOrGenerateInsiderSummary) and
/// system callers (alert delivery) wrap it with their own charging/persistence rules.
/// <paramref name="anchor"/> must have its Stock loaded.
/// </summary>
public interface IInsiderSummaryGenerator
{
    Task<InsiderSummaryContentDto> GenerateAsync(
        InsiderTrade anchor, DateOnly anchorDate, CancellationToken ct = default);
}
