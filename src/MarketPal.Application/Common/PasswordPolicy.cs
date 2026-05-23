namespace MarketPal.Application.Common;

public static class PasswordPolicy
{
    public const int MinLength = 8;

    public static bool IsStrong(string password)
    {
        if (string.IsNullOrEmpty(password) || password.Length < MinLength) return false;
        var hasLetter = password.Any(char.IsLetter);
        var hasDigit = password.Any(char.IsDigit);
        return hasLetter && hasDigit;
    }
}
