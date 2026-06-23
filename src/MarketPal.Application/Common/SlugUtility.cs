using System.Globalization;
using System.Text;

namespace MarketPal.Application.Common;

public static class SlugUtility
{
    public const int DefaultMaxLength = 64;

    public static readonly IReadOnlySet<string> ReservedSlugs = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "holdings", "performance", "quarters", "options", "common", "all"
    };

    public static bool IsReserved(string slug) => ReservedSlugs.Contains(slug);

    public static string Slugify(string value, int maxLength = DefaultMaxLength)
    {
        if (string.IsNullOrWhiteSpace(value)) return string.Empty;

        var normalized = value.Normalize(NormalizationForm.FormKD);
        var builder = new StringBuilder(normalized.Length);
        var lastHyphen = true;

        foreach (var ch in normalized)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(ch) == UnicodeCategory.NonSpacingMark)
                continue;

            if (char.IsLetterOrDigit(ch))
            {
                builder.Append(char.ToLowerInvariant(ch));
                lastHyphen = false;
            }
            else if (!lastHyphen && builder.Length > 0)
            {
                builder.Append('-');
                lastHyphen = true;
            }

            if (builder.Length >= maxLength) break;
        }

        while (builder.Length > 0 && builder[^1] == '-')
            builder.Length--;

        return builder.ToString();
    }

    public static string Disambiguate(string baseSlug, ISet<string> takenSlugs)
    {
        if (!takenSlugs.Contains(baseSlug)) return baseSlug;

        for (var n = 2; n < 10_000; n++)
        {
            var candidate = $"{baseSlug}-{n}";
            if (!takenSlugs.Contains(candidate)) return candidate;
        }

        throw new InvalidOperationException($"Could not disambiguate slug '{baseSlug}' within 10000 attempts");
    }
}
