using System.Text.Json;
using System.Text.Json.Nodes;
using MarketPal.Application.Common.Interfaces;
using MarketPal.Domain.Ai;
using MarketPal.Domain.Auth;

namespace MarketPal.Application.Ai;

/// <summary>
/// English-canonical localization for AI summaries. English content is always present and served as-is
/// for non-Czech users. For Czech users, the English prose is translated once with a cheap model,
/// persisted to <see cref="AiSummary.ContentCs"/>, and reused thereafter. Code fields (outlook/sentiment)
/// are never sent to the translator — they're copied through verbatim — so the structure is preserved.
/// </summary>
public class SummaryLocalizer(IAnthropicClient anthropic, IAiSummaryRepository aiSummaryRepository)
    : ISummaryLocalizer
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<T> LocalizeAsync<T>(AiSummary summary, string language, CancellationToken ct = default)
        where T : class
    {
        var json = await ResolveJsonAsync(summary, language, ct);
        return JsonSerializer.Deserialize<T>(json, JsonOptions)
               ?? throw new InvalidOperationException("Failed to deserialize summary content.");
    }

    private async Task<string> ResolveJsonAsync(AiSummary summary, string language, CancellationToken ct)
    {
        // English is canonical and the default for everyone except Czech users.
        if (language != UserLanguages.Czech)
            return summary.Content;

        // Already translated → serve the cached Czech.
        if (!string.IsNullOrEmpty(summary.ContentCs))
            return summary.ContentCs;

        // First Czech view → translate once, cache globally, then serve. Fail open to English.
        try
        {
            var czech = await TranslateToCzechAsync(summary.Content, ct);
            await aiSummaryRepository.SetContentCsAsync(summary.Id, czech, ct);
            return czech;
        }
        catch
        {
            return summary.Content;
        }
    }

    // ── Translation ──────────────────────────────────────────────────────

    private async Task<string> TranslateToCzechAsync(string englishContentJson, CancellationToken ct)
    {
        // Translate only the prose fields; everything else in the object (e.g. the outlook/sentiment
        // code) is left exactly as-is by never sending it to the model.
        var node = JsonNode.Parse(englishContentJson)!.AsObject();

        var prose = new TranslatableProse(
            Summary: node["summary"]?.GetValue<string>() ?? string.Empty,
            Highlights: ReadStringList(node["highlights"]),
            Pros: ReadStringList(node["pros"]),
            Cons: ReadStringList(node["cons"]));

        var translated = await anthropic.GenerateStructuredAsync<TranslatableProse>(
            systemPrompt: TranslationSystemPrompt,
            userMessage: JsonSerializer.Serialize(prose, JsonOptions),
            toolName: "submit_translation",
            toolDescription: "Submit the Czech translation, preserving structure field-for-field.",
            inputSchema: ProseSchema,
            tier: AiModelTier.Cheap,
            ct: ct);

        node["summary"] = translated.Summary;
        node["highlights"] = ToJsonArray(translated.Highlights);
        node["pros"] = ToJsonArray(translated.Pros);
        node["cons"] = ToJsonArray(translated.Cons);

        return node.ToJsonString(JsonOptions);
    }

    private static List<string> ReadStringList(JsonNode? node) =>
        node is JsonArray array
            ? array.Select(x => x?.GetValue<string>() ?? string.Empty).ToList()
            : [];

    private static JsonArray ToJsonArray(IEnumerable<string> values) =>
        new(values.Select(v => (JsonNode)JsonValue.Create(v)!).ToArray());

    private static readonly object ProseSchema = new
    {
        type = "object",
        properties = new
        {
            summary = new { type = "string" },
            highlights = new { type = "array", items = new { type = "string" } },
            pros = new { type = "array", items = new { type = "string" } },
            cons = new { type = "array", items = new { type = "string" } }
        },
        required = new[] { "summary", "highlights", "pros", "cons" }
    };

    private const string TranslationSystemPrompt =
        "You are a professional financial translator localizing stock-market analysis from English into " +
        "Czech for Czech retail investors. Produce natural, fluent Czech the way a Czech financial " +
        "journalist would write it — convey meaning and tone, never translate word-for-word, and do not " +
        "add, remove, soften, or editorialize any content.\n\n" +
        "KEEP UNCHANGED (do not translate or inflect):\n" +
        "- Financial acronyms/terms Czech investors use in English or standard form: EPS, P/E, \"P/E ratio\", " +
        "PEG, EV/EBITDA, EBITDA, EBIT, ROE, ROA, ROIC, FCF, CAGR, YoY, QoQ, GAAP, guidance, ETF, IPO, M&A.\n" +
        "- Institution names in their conventional form: Fed, ECB, SEC, Wall Street.\n" +
        "- Company, brand, and product names, and ticker symbols (AAPL, Apple, iPhone).\n" +
        "- Numbers, percentages, currency symbols/codes ($, EUR, USD), dates, and units — reproduce exactly.\n\n" +
        "USE established Czech financial vocabulary where it reads naturally (revenue → tržby, net income → " +
        "čistý zisk, gross/operating margin → hrubá/provozní marže, earnings → výsledky hospodaření, free " +
        "cash flow → volný cash flow). Never force a Czech word where Czech analysts keep the English term " +
        "(don't render \"P/E ratio\" as \"poměr ceny k zisku\" or \"Fed\" as \"Federální rezervní systém\").\n\n" +
        "PRESERVE STRUCTURE EXACTLY: translate each list item in place and return the same number of items — " +
        "never merge, split, reorder, add, or drop them. Keep inline figures and tickers verbatim.\n\n" +
        "Return the translation via the submit_translation tool, matching the input field-for-field.";
}

/// <summary>The translatable prose fields shared by every AI-summary content shape.</summary>
public record TranslatableProse(string Summary, List<string> Highlights, List<string> Pros, List<string> Cons);
