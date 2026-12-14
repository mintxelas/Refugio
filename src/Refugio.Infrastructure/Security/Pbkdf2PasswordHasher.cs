using System.Security.Cryptography;
using Refugio.Domain.Common;

namespace Refugio.Infrastructure.Security;

/// <summary>PBKDF2-SHA256 (600k iterations, OWASP 2024) password hashing.</summary>
public class Pbkdf2PasswordHasher : IPasswordHasher
{
    private const int Iterations = 600_000;

    public string DummyHash { get; }

    public Pbkdf2PasswordHasher() => DummyHash = Hash("__dummy_timing_equalizer__");

    public string Hash(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(16);
        var hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, 32);
        return $"{Convert.ToBase64String(salt)}:{Convert.ToBase64String(hash)}";
    }

    public bool Verify(string password, string storedHash)
    {
        var parts = storedHash.Split(':');
        if (parts.Length != 2) return false;
        var salt = Convert.FromBase64String(parts[0]);
        var expected = Convert.FromBase64String(parts[1]);
        var actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, 32);
        return CryptographicOperations.FixedTimeEquals(actual, expected);
    }
}