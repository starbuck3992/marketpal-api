namespace MarketPal.Application.Common;

/// <summary>
/// Static currency → USD conversion lookup.
/// Used to normalize MarketCap (which FMP stores in local currency) for cross-currency comparisons.
/// Rates are approximate and should be reviewed/updated periodically.
/// Last review: 2026-04.
/// </summary>
public static class CurrencyToUsdConverter
{
    // Uses case-sensitive comparison — "GBP" and "GBp" are different (pound vs pence).
    private static readonly Dictionary<string, decimal> RatesToUsd = new(StringComparer.Ordinal)
    {
        ["USD"] = 1.00m,
        ["EUR"] = 1.09m,
        ["GBP"] = 1.27m,
        ["GBp"] = 0.0127m, // British pence = GBP / 100
        ["JPY"] = 0.0067m,
        ["CNY"] = 0.14m,
        ["INR"] = 0.012m,
        ["CAD"] = 0.73m,
        ["HKD"] = 0.128m,
        ["AUD"] = 0.65m,
        ["TWD"] = 0.031m,
        ["KRW"] = 0.00072m,
        ["SEK"] = 0.095m,
        ["THB"] = 0.028m,
        ["IDR"] = 0.000061m,
        ["CHF"] = 1.10m,
        ["ILS"] = 0.27m,
        ["ILA"] = 0.0027m, // Israeli agorot = ILS / 100
        ["DKK"] = 0.145m,
        ["BRL"] = 0.19m,
        ["PLN"] = 0.25m,
        ["SAR"] = 0.267m, // pegged ~3.75 SAR/USD
        ["NOK"] = 0.091m,
        ["SGD"] = 0.74m,
        ["MYR"] = 0.22m,
        ["RUB"] = 0.011m,
        ["ZAR"] = 0.054m,
        ["ZAc"] = 0.00054m, // South African cents = ZAR / 100
        ["MXN"] = 0.059m,
        ["NZD"] = 0.60m,
        ["TRY"] = 0.028m,
        ["CLP"] = 0.0011m,
        ["ARS"] = 0.001m,
        ["QAR"] = 0.275m, // pegged ~3.64 QAR/USD
        ["ISK"] = 0.0073m,
        ["AED"] = 0.272m, // pegged ~3.67 AED/USD
        ["CZK"] = 0.043m,
        ["HUF"] = 0.0028m,
        ["KWF"] = 0.00326m, // Kuwaiti fils = KWD / 1000 (KWD ≈ 3.26 USD)
        ["EGP"] = 0.02m,
        ["LBP"] = 0.0000112m, // hyperinflation — rate is volatile
        ["KES"] = 0.0077m,
        ["RON"] = 0.22m,
        ["VND"] = 0.000041m,
        ["KZT"] = 0.0020m,
        ["COP"] = 0.00024m,
        ["NGN"] = 0.00063m,
    };

    /// <summary>
    /// Converts an amount in the given currency to USD.
    /// Returns 0 for unknown or missing currency (naturally sorts to the end of DESC orderings).
    /// </summary>
    public static decimal ToUsd(decimal amount, string? currency)
    {
        if (string.IsNullOrEmpty(currency)) return 0m;
        return RatesToUsd.TryGetValue(currency, out var rate) ? amount * rate : 0m;
    }
}
