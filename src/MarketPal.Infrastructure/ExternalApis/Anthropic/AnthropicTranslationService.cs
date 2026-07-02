using MarketPal.Application.Common.Interfaces;

namespace MarketPal.Infrastructure.ExternalApis.Anthropic;

/// <summary>
/// English→Czech plain-text translator backed by Claude at <see cref="AiModelTier.Cheap"/>
/// (config <c>Anthropic:TranslationModel</c>). Consolidated onto the same provider as AI-summary
/// translation (<c>ISummaryLocalizer</c>) so there is a single translation vendor + prompt style.
/// The service just translates; callers own fail-open + caching (e.g. company descriptions in
/// <c>GetStockByTickerHandler.ResolveDescriptionAsync</c>).
/// </summary>
public class AnthropicTranslationService(IAnthropicClient anthropic) : ITranslationService
{
    private const string SystemPrompt =
        "You are a professional financial translator. Translate the user's text from English into natural, " +
        "fluent Czech as a Czech financial journalist would write it — convey meaning, never word-for-word. " +
        "Rules:\n" +
        "- Return ONLY the translation, preserving the original formatting and tone; do not add or drop content.\n" +
        "- Do NOT translate proper names (people, companies, products, brands) or ticker symbols.\n" +
        "- Keep finance terms/acronyms Czech investors use in English: EPS, P/E, PEG, EV/EBITDA, EBITDA, EBIT, " +
        "ROE, ROA, ROIC, FCF, CAGR, YoY, GAAP, ETF, IPO, CEO, CFO, market cap, free cash flow, dividend yield, " +
        "Fed, ECB, SEC, NYSE, NASDAQ, S&P 500.\n" +
        "- Reproduce numbers, percentages, currency symbols/codes, dates, and units exactly.\n" +
        "Return the translation via the submit_translation tool.";

    private static readonly object Schema = new
    {
        type = "object",
        properties = new { translation = new { type = "string" } },
        required = new[] { "translation" }
    };

    public async Task<string> TranslateToCzechAsync(string text, CancellationToken ct = default)
    {
        var result = await anthropic.GenerateStructuredAsync<TranslationResult>(
            systemPrompt: SystemPrompt,
            userMessage: text,
            toolName: "submit_translation",
            toolDescription: "Submit the Czech translation of the text.",
            inputSchema: Schema,
            tier: AiModelTier.Cheap,
            ct: ct);

        return result.Translation;
    }

    private sealed record TranslationResult(string Translation);
}
