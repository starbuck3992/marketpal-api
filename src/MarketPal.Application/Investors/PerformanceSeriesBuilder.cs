using MarketPal.Application.Investors.Dtos;

namespace MarketPal.Application.Investors;

/// <summary>
/// Compounds per-quarter returns into the cumulative series the FE charts.
/// The S&amp;P 500 quarterly return is derived as ReturnPct − VsSpyPct (FMP reports
/// the relative figure in percentage points). Quarters missing either value are
/// dropped from BOTH lines so the two stay comparable.
/// </summary>
internal static class PerformanceSeriesBuilder
{
    /// <summary>
    /// Sanity bound on a single quarter's return. FMP's early-life quarters for
    /// small funds report inflows as returns (+9900% when AUM 100×es), which both
    /// poisons the chart and can overflow decimal compounding. The best real
    /// quarters in history are well under +100%.
    /// </summary>
    public const decimal MaxSaneQuarterlyReturnPct = 300m;

    // Stop compounding before decimal.MaxValue (~7.9e28) can be hit.
    private const decimal MaxCumulativeFactor = 1e20m;

    public static List<PerformanceSeriesPointDto> Build(
        IEnumerable<(int Year, int Quarter, decimal? ReturnPct, decimal? VsSpyPct)> quarters)
    {
        var cumulative = 1m;
        var spyCumulative = 1m;
        var points = new List<PerformanceSeriesPointDto>();

        foreach (var q in quarters.OrderBy(x => x.Year).ThenBy(x => x.Quarter))
        {
            if (q.ReturnPct is null || q.VsSpyPct is null) continue;
            if (Math.Abs(q.ReturnPct.Value) > MaxSaneQuarterlyReturnPct) continue;
            if (cumulative > MaxCumulativeFactor || spyCumulative > MaxCumulativeFactor) break;

            cumulative *= 1m + q.ReturnPct.Value / 100m;
            spyCumulative *= 1m + (q.ReturnPct.Value - q.VsSpyPct.Value) / 100m;

            points.Add(new PerformanceSeriesPointDto(
                Year: q.Year,
                Quarter: q.Quarter,
                Label: InvestorsMapper.FormatQuarterLabel(q.Year, q.Quarter),
                CumulativeReturnPct: Math.Round((cumulative - 1m) * 100m, 2),
                SpyCumulativeReturnPct: Math.Round((spyCumulative - 1m) * 100m, 2)));
        }

        return points;
    }
}
