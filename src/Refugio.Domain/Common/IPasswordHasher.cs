namespace Refugio.Domain.Common;

/// <summary>
/// Hashes and verifies passwords. Crypto is infrastructure, so the implementation
/// (PBKDF2) lives there; the Volunteer aggregate receives an instance through its
/// methods and never touches the algorithm itself.
/// </summary>
public interface IPasswordHasher
{
    /// <summary>Hashes a plaintext password with a fresh random salt.</summary>
    string Hash(string password);

    /// <summary>Verifies a plaintext password against a stored hash. False for malformed hashes.</summary>
    bool Verify(string password, string hash);

    /// <summary>
    /// A pre-computed hash used as a timing equalizer: when no login candidate is found,
    /// verifying against it runs the full hashing work so response time does not reveal
    /// whether the email exists.
    /// </summary>
    string DummyHash { get; }
}