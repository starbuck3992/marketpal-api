using MarketPal.Domain.Common;

namespace MarketPal.Domain.Ai;

/// <summary>
/// A single AI-generated summary, generated once and shared across all users. Keyed by
/// (<see cref="SummaryType"/>, <see cref="TargetKey"/>) — e.g. type "Earnings" + key
/// "{stockId}:{yyyy-MM-dd}". Loose-coupled (no FK to the underlying event) so summaries
/// survive even if the source row is replaced/deleted. Users gain access via
/// <see cref="AiSummaryUnlock"/>. This same table backs future insider/13F summaries.
/// </summary>
public class AiSummary : BaseEntity
{
    public required string SummaryType { get; set; }
    public required string TargetKey { get; set; }
    public required string Content { get; set; } // JSON payload (shape depends on SummaryType)

    /// <summary>
    /// Czech translation of <see cref="Content"/> (same JSON shape). Null until a Czech-language user
    /// first requests this summary; then translated once and shared globally — the English-canonical +
    /// lazy-translation model. English-language users never populate it.
    /// </summary>
    public string? ContentCs { get; set; }
}
