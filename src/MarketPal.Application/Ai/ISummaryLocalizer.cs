using MarketPal.Domain.Ai;

namespace MarketPal.Application.Ai;

/// <summary>
/// Returns an AI summary's content in the user's language. English is the canonical content and the
/// default for everyone; for Czech users it lazily translates the English content once (via a cheap
/// model), caches it on the summary row, and serves it — falling back to English if translation fails.
/// Only the prose fields are translated; code fields (e.g. outlook/sentiment) are preserved verbatim.
/// </summary>
public interface ISummaryLocalizer
{
    Task<T> LocalizeAsync<T>(AiSummary summary, string language, CancellationToken ct = default) where T : class;
}
