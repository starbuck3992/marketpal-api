using System.Net.Mail;

namespace MarketPal.Application.Common;

/// <summary>
/// Single source of truth for "is this a syntactically valid email". Used by the email
/// registration and email-link flows so both apply exactly the same rule. Normalization
/// (trim + lowercase) stays at the call site — this only judges validity.
/// </summary>
public static class EmailValidator
{
    public static bool IsValid(string? email)
    {
        if (string.IsNullOrWhiteSpace(email)) return false;
        return MailAddress.TryCreate(email, out _);
    }
}
