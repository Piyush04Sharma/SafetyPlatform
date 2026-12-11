using System.Security.Cryptography;

namespace SafetyPlatform.Services;

public interface IPasswordService
{
    string Hash(string password, out string salt);
    bool Verify(string password, string hash, string salt);
}

/// <summary>PBKDF2 (SHA-256, 100k iterations) password hashing.</summary>
public class PasswordService : IPasswordService
{
    private const int Iterations = 100_000;

    public string Hash(string password, out string salt)
    {
        var saltBytes = RandomNumberGenerator.GetBytes(16);
        salt = Convert.ToBase64String(saltBytes);
        return Convert.ToBase64String(Rfc2898DeriveBytes.Pbkdf2(password, saltBytes, Iterations, HashAlgorithmName.SHA256, 32));
    }

    public bool Verify(string password, string hash, string salt)
    {
        var computed = Rfc2898DeriveBytes.Pbkdf2(password, Convert.FromBase64String(salt), Iterations, HashAlgorithmName.SHA256, 32);
        return CryptographicOperations.FixedTimeEquals(computed, Convert.FromBase64String(hash));
    }
}
