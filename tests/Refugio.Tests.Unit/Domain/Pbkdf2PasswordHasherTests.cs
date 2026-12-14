using Refugio.Infrastructure.Security;

namespace Refugio.Tests.Domain;

public class Pbkdf2PasswordHasherTests
{
    private readonly Pbkdf2PasswordHasher hasher = new();

    [Fact]
    public void Hash_ProducesValidTwoPart_Format()
    {
        var hash = hasher.Hash("password123");
        var parts = hash.Split(':');
        Assert.Equal(2, parts.Length);
        Assert.NotEmpty(parts[0]);
        Assert.NotEmpty(parts[1]);
    }

    [Fact]
    public void Hash_ProducesDifferentValues_ForSameInput()
    {
        var h1 = hasher.Hash("same");
        var h2 = hasher.Hash("same");
        Assert.NotEqual(h1, h2); // different random salts
    }

    [Fact]
    public void Verify_ReturnsTrue_ForCorrectPassword()
    {
        var hash = hasher.Hash("mySecret");
        Assert.True(hasher.Verify("mySecret", hash));
    }

    [Fact]
    public void Verify_ReturnsFalse_ForWrongPassword()
    {
        var hash = hasher.Hash("correctPassword");
        Assert.False(hasher.Verify("wrongPassword", hash));
    }

    [Fact]
    public void Verify_ReturnsFalse_ForMalformedHash_NoColon()
    {
        Assert.False(hasher.Verify("password", "notavalidhashstring"));
    }

    [Fact]
    public void Verify_ReturnsFalse_ForEmptyString()
    {
        Assert.False(hasher.Verify("password", ""));
    }

    [Fact]
    public void Verify_ReturnsFalse_ForTooManyColons()
    {
        Assert.False(hasher.Verify("password", "a:b:c"));
    }

    [Fact]
    public void Verify_ReturnsTrue_WithLongPassword()
    {
        var pw = new string('x', 256);
        var hash = hasher.Hash(pw);
        Assert.True(hasher.Verify(pw, hash));
    }

    [Fact]
    public void Verify_ReturnsFalse_CaseSensitive()
    {
        var hash = hasher.Hash("Password");
        Assert.False(hasher.Verify("password", hash));
    }

    [Fact]
    public void DummyHash_IsValidFormat_AndNeverMatches()
    {
        Assert.Equal(2, hasher.DummyHash.Split(':').Length);
        Assert.False(hasher.Verify("anything", hasher.DummyHash));
    }
}