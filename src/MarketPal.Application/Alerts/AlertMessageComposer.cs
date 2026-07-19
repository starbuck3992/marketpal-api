using System.Globalization;
using System.Net;
using System.Text;
using MarketPal.Application.Common.Models;
using MarketPal.Domain.Alerts;
using MarketPal.Domain.Auth;

namespace MarketPal.Application.Alerts;

/// <summary>The reported earnings numbers an earnings message adds on top of the base alert. The AI
/// prose (if any) is passed separately to <see cref="AlertMessageComposer.Compose"/> since it applies
/// to both earnings and insider alerts.</summary>
public record EarningsEnrichment(
    decimal? EpsActual, decimal? EpsEstimated, decimal? EpsSurprisePct,
    decimal? RevenueActual, decimal? RevenueEstimated, decimal? RevenueSurprisePct);

/// <summary>One composed notification, shaped for both channels.</summary>
public record ComposedAlertMessage(string EmailSubject, string EmailHtml, DiscordDmMessage Discord);

/// <summary>
/// The single template source for alert notifications (third-party-integration.md §5): builds the
/// localized (en/cs) subject/body for each alert kind once, then shapes it into an HTML email and a
/// Discord embed. Pure — no I/O. User-supplied text (alert name) and AI prose are HTML-encoded.
/// </summary>
public static class AlertMessageComposer
{
    public static ComposedAlertMessage Compose(
        AlertFire fire, string language, EarningsEnrichment? earnings = null, string? aiSummaryText = null)
    {
        var cs = language == UserLanguages.Czech;
        var alert = fire.Alert;
        var ticker = alert.Stock.Ticker;

        string title;
        var lines = new List<string>();
        var fields = new List<DiscordDmField>();

        if (alert.Type == AlertType.MetricThreshold)
        {
            var op = OperatorSymbol(alert.Operator);
            title = cs
                ? $"{ticker}: {alert.MetricName} protnul váš práh"
                : $"{ticker}: {alert.MetricName} crossed your threshold";
            lines.Add(cs
                ? $"{alert.MetricName} je nyní {Fmt(fire.ObservedValue)} (váš práh: {op} {Fmt(fire.ThresholdValueAtFire)})."
                : $"{alert.MetricName} is now {Fmt(fire.ObservedValue)} (your threshold: {op} {Fmt(fire.ThresholdValueAtFire)}).");
            if (fire.FiredForPeriod is not null)
                lines.Add(cs ? $"Vykazované období: {fire.FiredForPeriod}." : $"Reporting period: {fire.FiredForPeriod}.");

            fields.Add(new DiscordDmField(cs ? "Hodnota" : "Value", Fmt(fire.ObservedValue)));
            fields.Add(new DiscordDmField(cs ? "Váš práh" : "Your threshold", $"{op} {Fmt(fire.ThresholdValueAtFire)}"));
            if (fire.FiredForPeriod is not null)
                fields.Add(new DiscordDmField(cs ? "Období" : "Period", fire.FiredForPeriod));
        }
        else if (alert.EventType == ReportEventType.Earnings)
        {
            title = cs
                ? $"{ticker}: výsledky hospodaření jsou venku"
                : $"{ticker}: earnings results are out";
            lines.Add(cs
                ? $"Společnost {alert.Stock.Name} zveřejnila výsledky za {fire.FiredForPeriod}."
                : $"{alert.Stock.Name} reported earnings for {fire.FiredForPeriod}.");

            if (earnings is not null)
            {
                var eps = FormatActualVsEstimate(earnings.EpsActual, earnings.EpsEstimated, earnings.EpsSurprisePct, cs);
                var revenue = FormatActualVsEstimate(earnings.RevenueActual, earnings.RevenueEstimated, earnings.RevenueSurprisePct, cs);
                if (eps is not null)
                {
                    lines.Add($"EPS: {eps}");
                    fields.Add(new DiscordDmField("EPS", eps));
                }
                if (revenue is not null)
                {
                    lines.Add((cs ? "Tržby: " : "Revenue: ") + revenue);
                    fields.Add(new DiscordDmField(cs ? "Tržby" : "Revenue", revenue));
                }
            }
        }
        else
        {
            title = cs
                ? $"{ticker}: nové hlášení insiderů"
                : $"{ticker}: new insider filing";
            lines.Add(cs
                ? $"Pro {alert.Stock.Name} bylo podáno nové hlášení o obchodech insiderů (formulář 4/5)."
                : $"A new insider trading filing (Form 4/5) was reported for {alert.Stock.Name}.");
        }

        var footer = cs
            ? $"Upozornění „{alert.Name}“ · MarketPal"
            : $"Alert \"{alert.Name}\" · MarketPal";

        return new ComposedAlertMessage(
            EmailSubject: title,
            EmailHtml: BuildEmailHtml(title, lines, aiSummaryText, footer, cs),
            Discord: BuildDiscordMessage(title, lines, fields, aiSummaryText, footer));
    }

    // ── shaping ──────────────────────────────────────────────────────────

    private static string BuildEmailHtml(
        string title, List<string> lines, string? aiSummary, string footer, bool cs)
    {
        var sb = new StringBuilder();
        sb.Append("<div style=\"font-family:Arial,Helvetica,sans-serif;max-width:560px;margin:0 auto;color:#222\">");
        sb.Append($"<h2 style=\"margin:16px 0 8px\">{WebUtility.HtmlEncode(title)}</h2>");
        foreach (var line in lines)
            sb.Append($"<p style=\"margin:6px 0\">{WebUtility.HtmlEncode(line)}</p>");
        if (!string.IsNullOrWhiteSpace(aiSummary))
        {
            var heading = cs ? "Shrnutí AI" : "AI summary";
            sb.Append($"<h3 style=\"margin:14px 0 6px\">{heading}</h3>");
            sb.Append($"<p style=\"margin:6px 0\">{WebUtility.HtmlEncode(aiSummary)}</p>");
        }
        sb.Append($"<p style=\"margin:18px 0 8px;font-size:12px;color:#777\">{WebUtility.HtmlEncode(footer)}</p>");
        sb.Append("</div>");
        return sb.ToString();
    }

    private static DiscordDmMessage BuildDiscordMessage(
        string title, List<string> lines, List<DiscordDmField> fields, string? aiSummary, string footer)
    {
        var description = new StringBuilder(string.Join("\n", lines));
        if (!string.IsNullOrWhiteSpace(aiSummary))
            description.Append("\n\n").Append(aiSummary);
        description.Append("\n\n").Append(footer);
        return new DiscordDmMessage(title, description.ToString(), fields);
    }

    // ── formatting ───────────────────────────────────────────────────────

    private static string? FormatActualVsEstimate(decimal? actual, decimal? estimated, decimal? surprisePct, bool cs)
    {
        if (actual is null && estimated is null) return null;

        var vs = cs ? "odhad" : "est.";
        var text = $"{Fmt(actual)} ({vs} {Fmt(estimated)}";
        if (surprisePct is not null)
            text += $", {(surprisePct >= 0 ? "+" : "")}{surprisePct.Value.ToString("0.##", CultureInfo.InvariantCulture)}%";
        return text + ")";
    }

    /// <summary>Compact invariant number: 1.5B / 23.4M for large magnitudes, plain decimals otherwise.</summary>
    private static string Fmt(decimal? value)
    {
        if (value is null) return "—";
        var v = value.Value;
        var abs = Math.Abs(v);
        return abs switch
        {
            >= 1_000_000_000m => (v / 1_000_000_000m).ToString("0.##", CultureInfo.InvariantCulture) + "B",
            >= 1_000_000m => (v / 1_000_000m).ToString("0.##", CultureInfo.InvariantCulture) + "M",
            _ => v.ToString("0.####", CultureInfo.InvariantCulture)
        };
    }

    private static string OperatorSymbol(AlertOperator? op) => op switch
    {
        AlertOperator.GreaterThan => ">",
        AlertOperator.LessThan => "<",
        AlertOperator.GreaterThanOrEqual => "≥",
        AlertOperator.LessThanOrEqual => "≤",
        AlertOperator.EqualTo => "=",
        _ => "?"
    };
}
