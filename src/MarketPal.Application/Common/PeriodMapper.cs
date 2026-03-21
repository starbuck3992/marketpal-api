namespace MarketPal.Application.Common;

public static class PeriodMapper
{
    public static List<string> ToDbPeriods(string fmpPeriod) => fmpPeriod switch
    {
        "annual" => ["FY"],
        "quarter" => ["Q1", "Q2", "Q3", "Q4"],
        _ => throw new ArgumentException($"Invalid period: {fmpPeriod}")
    };
}
