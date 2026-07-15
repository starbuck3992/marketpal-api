namespace MarketPal.Application.Common.Settings;

/// <summary>
/// Alerting limits, bound from the "Alerts" config section so they can be tuned without a deploy.
/// <see cref="EnabledLimits"/> caps how many alerts a user may have ENABLED at once, by effective plan
/// (no subscription = <see cref="EnabledLimitsConfig.NoSubscription"/>). <see cref="TotalAlertCap"/> is a
/// flat anti-abuse ceiling on the TOTAL number of alerts (enabled + disabled) a user may create.
/// </summary>
public class AlertOptions
{
    public const string SectionName = "Alerts";

    public EnabledLimitsConfig EnabledLimits { get; set; } = new();

    /// <summary>Hard cap on total alerts per user (enabled + disabled). Must be ≥ the largest tier limit.</summary>
    public int TotalAlertCap { get; set; } = 200;
}

public class EnabledLimitsConfig
{
    /// <summary>No subscription and not a Patreon member — cannot enable any alert.</summary>
    public int NoSubscription { get; set; }
    public int Tier1 { get; set; }
    public int Tier2 { get; set; }
    public int Tier3 { get; set; }
}
