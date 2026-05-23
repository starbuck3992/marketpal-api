namespace MarketPal.Application.Common.Interfaces;

public interface IPasswordHasher
{
    string Hash(string password);

    /// <summary>Returns true when the provided password matches the stored hash.</summary>
    bool Verify(string hash, string password);
}
