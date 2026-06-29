namespace MarketPal.Application.Ai.Dtos;

/// <summary>
/// The AI-generated insider-activity summary. This is both what Claude returns (via tool_use) and
/// what is persisted (JSON) in <see cref="MarketPal.Domain.Ai.AiSummary.Content"/> and returned to
/// the FE. It covers a stock's insider trades in the 90 days up to an anchor transaction date.
/// </summary>
public record InsiderSummaryContentDto(
    string Summary,
    List<string> Highlights,
    List<string> Pros,
    List<string> Cons,
    string Sentiment); // "Bullish" | "Bearish" | "Neutral"
