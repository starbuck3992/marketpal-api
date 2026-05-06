using System.Collections.Concurrent;
using System.Globalization;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;

namespace MarketPal.Application.Common;

/// <summary>
/// Computes a stable SHA-256 hash over the FMP-sourced fields of a financial
/// statement DTO or entity. Used to detect FMP historical restatements without
/// having to load full rows from the database.
/// </summary>
/// <remarks>
/// The same input value must always produce the same hex string regardless of
/// machine culture, decimal scale, or DateTime kind. Anything that breaks that
/// invariant breaks change detection. Read the comments below before tweaking.
/// </remarks>
public static class FinancialStatementHasher
{
    private static readonly HashSet<string> IgnoredProperties = new(StringComparer.Ordinal)
    {
        "Id",          // random GUID, not FMP-sourced
        "StockId",     // internal FK, derived from Symbol
        "Symbol",      // FMP DTO equivalent of StockId — excluded so DTO and entity hash to the same value
        "CreatedAt",   // internal timestamp
        "UpdatedAt",   // internal timestamp
        "Hash",        // self-referential
        "Stock"        // navigation property
    };

    private static readonly ConcurrentDictionary<Type, PropertyInfo[]> PropCache = new();

    // Pipe never appears in any FMP-sourced value (Cik is digits, currency is letters,
    // periods are Q1/FY, dates are ISO, decimals are digits/dot/minus).
    private const char Delimiter = '|';
    private const string NullSentinel = "<NULL>";

    public static string Compute<T>(T value) where T : notnull
    {
        var props = PropCache.GetOrAdd(typeof(T), GetHashedProperties);

        var sb = new StringBuilder(props.Length * 24);
        foreach (var prop in props)
        {
            sb.Append(prop.Name);
            sb.Append('=');
            sb.Append(FormatValue(prop.GetValue(value)));
            sb.Append(Delimiter);
        }

        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(sb.ToString()));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }

    private static PropertyInfo[] GetHashedProperties(Type type) =>
        type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => p.CanRead && !IgnoredProperties.Contains(p.Name))
            .OrderBy(p => p.Name, StringComparer.Ordinal)
            .ToArray();

    private static string FormatValue(object? v) => v switch
    {
        null => NullSentinel,
        // Decimal scale must not affect the hash: 1.50m and 1.5m must produce the same string.
        decimal d => d.ToString("0.############################", CultureInfo.InvariantCulture),
        // DateTime: format ticks/components only — ignore Kind. The entity stores AcceptedDate as
        // Utc while the FMP DTO arrives as Unspecified; both must hash identically.
        DateTime dt => dt.ToString("yyyy-MM-ddTHH:mm:ss.fffffff", CultureInfo.InvariantCulture),
        DateOnly d => d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
        _ => v.ToString() ?? NullSentinel
    };
}
