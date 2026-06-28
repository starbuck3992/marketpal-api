namespace MarketPal.Domain.Auth;

/// <summary>
/// Supported UI/content languages, as locale codes (what the FE sends/receives). Stored on
/// <see cref="User.Language"/> and used to decide which language of AI summaries and company
/// descriptions to serve. Czech is the default for now; users can switch later.
/// </summary>
public static class UserLanguages
{
    public const string English = "en";
    public const string Czech = "cs";

    public const string Default = Czech;

    public static bool IsSupported(string? language) => language is English or Czech;
}
