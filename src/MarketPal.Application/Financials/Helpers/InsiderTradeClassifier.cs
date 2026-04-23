namespace MarketPal.Application.Financials.Helpers;

/// <summary>
/// Classifies insider trades into sentiment-based categories for FE rendering.
/// Maps raw FMP TransactionType + AcquisitionOrDisposition values into grouped
/// labels that are easier to filter and visualise on charts.
/// </summary>
public static class InsiderTradeClassifier
{
    // Transaction category — groups related transaction types together for FE filter chips.
    public const string CategoryOpenMarketBuy = "OpenMarketBuy";
    public const string CategoryOpenMarketSell = "OpenMarketSell";
    public const string CategoryOptionExercise = "OptionExercise";
    public const string CategoryAward = "Award";
    public const string CategoryGift = "Gift";
    public const string CategoryOther = "Other";

    // Sentiment direction — for FE dot color-coding on the chart.
    public const string SentimentBullish = "Bullish";
    public const string SentimentBearish = "Bearish";
    public const string SentimentNeutral = "Neutral";

    /// <summary>
    /// Maps a TransactionType code (first character of the FMP value, e.g. "P-Purchase" -> 'P')
    /// to a high-level category. See CLAUDE.md insider-trading notes for reference.
    /// </summary>
    public static string GetCategory(string transactionType)
    {
        var code = GetCode(transactionType);
        return code switch
        {
            'P' => CategoryOpenMarketBuy,
            'S' => CategoryOpenMarketSell,
            'M' or 'C' or 'X' or 'O' => CategoryOptionExercise,
            'A' or 'F' => CategoryAward,
            'G' or 'W' or 'D' => CategoryGift,
            _ => CategoryOther
        };
    }

    /// <summary>
    /// Derives a simple sentiment label from the transaction type.
    /// Only open-market trades (P/S) are strong signals — everything else is neutral.
    /// </summary>
    public static string GetSentiment(string transactionType)
    {
        var code = GetCode(transactionType);

        if (code == 'P') return SentimentBullish;
        if (code == 'S') return SentimentBearish;

        // Option exercises, awards, gifts etc. — not a conviction signal
        return SentimentNeutral;
    }

    /// <summary>
    /// Calculates total transaction value (price × quantity).
    /// </summary>
    public static decimal GetTransactionValue(decimal securitiesTransacted, decimal price)
        => securitiesTransacted * price;

    /// <summary>
    /// Calculates what % of the insider's position this transaction represents.
    /// SecuritiesOwned is the value AFTER the transaction, so we derive the "before" amount:
    ///   - Disposition (D): before = owned + transacted  → % = transacted / before
    ///   - Acquisition (A): before = owned - transacted  → % = transacted / owned (after)
    /// Returns null when the denominator would be zero or the inputs don't make sense.
    /// </summary>
    public static decimal? GetPercentageOfHoldings(
        decimal securitiesTransacted,
        decimal securitiesOwned,
        string acquisitionOrDisposition)
    {
        if (securitiesTransacted <= 0) return null;

        var isDisposition = acquisitionOrDisposition == "D";

        // Position size before the transaction
        var positionBefore = isDisposition
            ? securitiesOwned + securitiesTransacted
            : securitiesOwned; // for acquisition, "after" already includes the buy

        if (positionBefore <= 0) return null;

        var pct = securitiesTransacted / positionBefore * 100m;
        return Math.Round(pct, 2);
    }

    /// <summary>
    /// Strips the amendment suffix from a form type so FE can filter with a single value.
    /// "4" -> "4", "4/A" -> "4", "3/A" -> "3".
    /// </summary>
    public static string GetFormTypeBase(string formType)
    {
        if (string.IsNullOrEmpty(formType)) return formType;
        var slashIndex = formType.IndexOf('/');
        return slashIndex < 0 ? formType : formType[..slashIndex];
    }

    private static char GetCode(string transactionType)
    {
        if (string.IsNullOrEmpty(transactionType)) return '\0';
        return transactionType[0];
    }
}
