using MarketPal.Application.Common.Interfaces;
using Microsoft.AspNetCore.Identity;

namespace MarketPal.Infrastructure.Auth;

public class PasswordHasher : IPasswordHasher
{
    // PasswordHasher<T> is a stateless wrapper around PBKDF2-SHA256 (default v3 format,
    // 100k iterations, 128-bit salt). TUser is a marker only — we don't pass entities through.
    private readonly PasswordHasher<object> _inner = new();

    // HashPassword / VerifyHashedPassword require a TUser argument, but the default
    // PasswordHasher implementation never reads it. The parameter only matters in custom
    // subclasses that inspect user state (e.g. SecurityStamp). We pass this shared dummy
    // instance to satisfy the signature without allocating a new object on every call.
    private static readonly object Marker = new();

    public string Hash(string password) => _inner.HashPassword(Marker, password);

    public bool Verify(string hash, string password)
    {
        var result = _inner.VerifyHashedPassword(Marker, hash, password);
        return result is PasswordVerificationResult.Success
            or PasswordVerificationResult.SuccessRehashNeeded;
    }
}
