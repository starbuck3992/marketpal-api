namespace MarketPal.Domain.Alerts;

/// <summary>
/// Comparison a metric-threshold alert applies (metric &lt;operator&gt; threshold).
/// Stored as a string in the DB (see AlertConfiguration).
/// </summary>
public enum AlertOperator
{
    GreaterThan,            // >
    LessThan,               // <
    GreaterThanOrEqual,     // >=
    LessThanOrEqual,        // <=
    EqualTo                 // =
}
