namespace MarketPal.Application.Reports;

/// <summary>
/// String constants for report types stored in <c>Report.Type</c>.
/// New report categories add a constant here so the value is consistent
/// across migrations, queries, and DTOs.
/// </summary>
public static class ReportTypes
{
    public const string WatchlistWeekly = "WatchlistWeekly";
}
