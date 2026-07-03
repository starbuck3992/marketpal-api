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
    public static List<PerformanceSeriesPointDto> Build(
        IEnumerable<(int Year, int Quarter, decimal? ReturnPct, decimal? VsSpyPct)> quarters)
    {
        var cumulative = 1m;
        var spyCumulative = 1m;
        var points = new List<PerformanceSeriesPointDto>();

        foreach (var q in quarters.OrderBy(x => x.Year).ThenBy(x => x.Quarter))
        {
            if (q.ReturnPct is null || q.VsSpyPct is null) continue;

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
