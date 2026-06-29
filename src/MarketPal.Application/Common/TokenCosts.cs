namespace MarketPal.Application.Common;

/// <summary>
/// Canonical token costs charged to a user's <see cref="MarketPal.Domain.Auth.User.TokenBalance"/>
/// for AI-powered features. Defined centrally so cost adjustments touch a single file and so
/// FE/BE stay in agreement on what each feature consumes.
///
/// Charging conventions:
/// - Debit is atomic via <see cref="MarketPal.Application.Common.Interfaces.IUserRepository.TryDebitTokensAsync"/>
///   — concurrent calls cannot double-spend.
/// - Debit happens before the expensive work (AI call, FMP fetches). Any exception after
///   debit refunds via <see cref="MarketPal.Application.Common.Interfaces.IUserRepository.AddTokensAsync"/>.
/// - Idempotent reads (e.g., AlreadyExists path) are free — the user already paid for that result.
/// </summary>
public static class TokenCosts
{
    public const int GenerateWatchlistWeekly = 40;

    /// <summary>
    /// Cost to unlock one earnings AI summary. Charged per user on first access (generation OR
    /// unlocking an already-cached summary); the same user's later views are free.
    /// </summary>
    public const int EarningsSummary = 20;

    /// <summary>
    /// Cost to unlock one insider-activity AI summary (a stock's insider trades in the 90 days up to
    /// an anchor transaction date). Same per-user-first-access charging as <see cref="EarningsSummary"/>.
    /// </summary>
    public const int InsiderSummary = 20;
}
