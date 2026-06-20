namespace MarketPal.Application.Common;

/// <summary>
/// Computes the earnings "surprise" — how far the reported actual beat (+) or missed (−) the
/// estimate, as a percentage. Shared by the earnings list query and the AI summary gather.
/// </summary>
public static class EarningsSurpriseCalculator
{
    /// <summary>
    /// (actual − estimated) / |estimated| × 100, rounded to 2dp. Null when either input is null
    /// or the estimate is 0 (avoids divide-by-zero / meaningless infinities).
    /// </summary>
    public static decimal? SurprisePct(decimal? actual, decimal? estimated)
    {
        if (actual is not { } a || estimated is not { } e || e == 0m)
            return null;

        return Math.Round((a - e) / Math.Abs(e) * 100m, 2);
    }
}
