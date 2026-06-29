namespace MarketPal.Application.Ai.Dtos;

/// <summary>
/// The AI-generated earnings summary. This is both what Claude returns (via tool_use) and what is
/// persisted (JSON) in <see cref="MarketPal.Domain.Ai.AiSummary.Content"/> and returned to the FE.
/// </summary>
public record EarningsSummaryContentDto(
    string Summary,
    List<string> Highlights,
    List<string> Pros,
    List<string> Cons,
    string Outlook); // "Bullish" | "Bearish" | "Neutral"
