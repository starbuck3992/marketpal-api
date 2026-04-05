namespace MarketPal.Application.Common;

public static class PeriodMapper
{
    private static readonly HashSet<string> ValidPeriods = ["FY", "Q1", "Q2", "Q3", "Q4"];

    public static bool IsValid(string period) => ValidPeriods.Contains(period);

    public static List<string> ToDbPeriods(string period) => period switch
    {
        "FY" => ["FY"],
        "Q1" or "Q2" or "Q3" or "Q4" => [period],
        _ => throw new ArgumentException($"Invalid period: {period}. Valid values: FY, Q1, Q2, Q3, Q4")
    };
}
